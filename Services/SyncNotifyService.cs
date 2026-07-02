using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace GsHoangAnh.Api.Services
{
    public class SyncNotifyService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<SyncNotifyService> _logger;
        private readonly FirebaseService _firebase;
        private readonly HttpClient _httpClient;

        public SyncNotifyService(
        ApplicationDbContext db,
        ILogger<SyncNotifyService> logger,
        FirebaseService firebase,
        IHttpClientFactory httpClientFactory)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _firebase = firebase ?? throw new ArgumentNullException(nameof(firebase));
            // _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            // lấy named client bạn đã config
            _httpClient = httpClientFactory.CreateClient("FcmRelay");
        }

        /// <summary>
        /// Đồng bộ đơn ăn trong ngày vào bảng FoodSyncs.
        /// Chỉ lấy fo.Status = Confirm | Finish và gộp theo người dùng trong ngày hiện tại.
        /// </summary>
        public async Task SyncFoodOrder()
        {
            try
            {
                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);

                // Lấy dữ liệu trong NGÀY hiện tại, dịch tốt về SQL Server
                var raw = await (
                    from fo in _db.FoodOrders
                    join u in _db.Users on fo.UserName equals u.UserName
                    where fo.OrderDate >= today && fo.OrderDate < tomorrow
                          && (fo.Status == StatusOrder.Confirm || fo.Status == StatusOrder.Finish)
                    select new
                    {
                        fo.OrderDate,
                        u.CardNo,
                        fo.UserName,
                        u.FullName,
                        fo.SupplierCode,
                        fo.Total
                    }
                ).ToListAsync();

                if (raw.Count == 0)
                {
                    _logger.LogInformation("[SyncFoodOrder] Không có dữ liệu trong ngày {date}.", today.ToString("yyyy-MM-dd"));
                    return;
                }

                // Gom nhóm theo người + NCC, 1 dòng/người (trong ngày)
                var grouped = raw
                    .GroupBy(x => new { x.UserName, x.FullName, x.CardNo, x.SupplierCode })
                    .Select(g => new
                    {
                        // Lưu logTime = today để đồng nhất trong ngày
                        LogTime = today,
                        CardNo = g.Key.CardNo,
                        PsnNo = g.Key.UserName,
                        PsnName = g.Key.FullName,
                        Other = g.Sum(z => z.Total),
                        CtrlNo = g.Key.SupplierCode == "NA" ? "42" : "30",
                        CtrlName = g.Key.SupplierCode == "NA" ? "河城" : "明華"
                    })
                    .ToList();

                if (grouped.Count == 0)
                {
                    _logger.LogInformation("[SyncFoodOrder] Không có dữ liệu sau khi nhóm.");
                    return;
                }

                // Chuẩn bị entity để insert
                var toInsert = grouped.Select(x => new FoodSync
                {
                    LogTime = x.LogTime,
                    CardNo = string.IsNullOrWhiteSpace(x.CardNo) ? "NO" : x.CardNo,
                    UserName = x.PsnNo,
                    PsnName = x.PsnName,
                    CtrlNo = x.CtrlNo,
                    CtrlName = x.CtrlName,
                    Other = FormatOther(x.Other),
                    DateCreated = DateTime.Now,
                    Flag = "N",
                    TransferTime = DateTime.Now
                }).ToList();

                // Lọc trùng trong 3 ngày gần nhất theo (CardNo, LogTime)
                var threeDaysAgo = DateTime.Now.AddDays(-3);

                var existedPairs = await _db.FoodSyncs
                    .Where(f => f.LogTime >= threeDaysAgo)
                    .Select(f => new { f.CardNo, f.LogTime })
                    .ToListAsync();

                var existedSet = new HashSet<(string CardNo, DateTime LogTime)>(
                    existedPairs.Select(e => (e.CardNo ?? "NO", e.LogTime.Date))
                );

                var newRows = toInsert
                    .Where(fs => !existedSet.Contains((fs.CardNo ?? "NO", fs.LogTime.Date)))
                    .ToList();

                if (newRows.Count > 0)
                {
                    await _db.FoodSyncs.AddRangeAsync(newRows);
                    await _db.SaveChangesAsync();
                    _logger.LogInformation("[SyncFoodOrder] Đã thêm {count} dòng FoodSync.", newRows.Count);
                }
                else
                {
                    _logger.LogInformation("[SyncFoodOrder] Không có dòng mới để thêm.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SyncFoodOrder] Lỗi xử lý.");
                WriteErrorFiles(ex);
            }
        }

        private static string FormatOther(decimal value)
        {
            // Nếu là số nguyên -> "123", ngược lại -> "123.45"
            if (decimal.Truncate(value) == value)
                return ((int)value).ToString(CultureInfo.InvariantCulture);
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static void WriteErrorFiles(Exception ex)
        {
            var logDir = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDir);

            var errorFile = Path.Combine(logDir, "errors-food-sync.txt");
            var warnFile = Path.Combine(logDir, "warnings-food-sync.txt");

            var errorMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error: {ex.Message}{Environment.NewLine}";
            var warningMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Warning: {ex}{Environment.NewLine}";

            try
            {
                var existing = File.Exists(errorFile) ? File.ReadAllText(errorFile) : string.Empty;
                File.WriteAllText(errorFile, errorMessage + existing);
            }
            catch { /* ignore */ }

            try
            {
                var existing = File.Exists(warnFile) ? File.ReadAllText(warnFile) : string.Empty;
                File.WriteAllText(warnFile, warningMessage + existing);
            }
            catch { /* ignore */ }
        }

        public async Task SyncManagerNotifyExistFactoryXX()
        {
            // Mỗi record: gửi tối đa 5 notify (CONT1..5) cho EMPID tương ứng.
            // Gửi xong (không lỗi throw ra ngoài) thì FLAG = "Y".
            const int minDelayMs = 500;   // delay tối thiểu giữa 2 notify
            const int maxDelayMs = 1000;  // delay tối đa (thêm jitter nhẹ)

            var rnd = new Random();

            try
            {
                // 1) Lấy tất cả dòng chưa gửi (FLAG != 'Y' hoặc NULL)
                var alerts = await _db.MnEntryAlerts
                    .Where(x => x.FLAG != "Y")
                    .OrderBy(x => x.Id)
                    .ToListAsync();

                if (alerts.Count == 0)
                {
                    _logger.LogInformation("[SyncManagerNotifyExisFactory] Không có cảnh báo nào mới.");
                    return;
                }

                // 2) Chuẩn bị map EMPID -> UserName (tạm coi EMPID = UserName)
                var empIds = alerts
                    .Select(a => a.EMPID)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var existedUsers = await _db.Users
                    .Where(u => empIds.Contains(u.UserName))
                    .Select(u => u.UserName)
                    .ToListAsync();

                var existedUserSet = new HashSet<string>(existedUsers, StringComparer.OrdinalIgnoreCase);

                int successRecord = 0;
                int skipRecord = 0;
                int errorRecord = 0;
                int totalNotify = 0;

                foreach (var alert in alerts)
                {
                    var userName = alert.EMPID?.Trim();
                    if (string.IsNullOrWhiteSpace(userName) || !existedUserSet.Contains(userName))
                    {
                        skipRecord++;
                        continue;
                    }

                    // gom các message theo từng CONTx
                    var messages = new List<string>();
                    if (!string.IsNullOrWhiteSpace(alert.CONT1)) messages.Add(alert.CONT1);
                    if (!string.IsNullOrWhiteSpace(alert.CONT2)) messages.Add(alert.CONT2);
                    if (!string.IsNullOrWhiteSpace(alert.CONT3)) messages.Add(alert.CONT3);
                    if (!string.IsNullOrWhiteSpace(alert.CONT4)) messages.Add(alert.CONT4);
                    if (!string.IsNullOrWhiteSpace(alert.CONT5)) messages.Add(alert.CONT5);

                    if (messages.Count == 0)
                    {
                        skipRecord++;
                        continue;
                    }

                    var recordOk = true;

                    foreach (var msg in messages)
                    {
                        try
                        {
                            // Mỗi CONTx = 1 notify riêng
                            await _firebase.SendBulkNotificationAsync(
                                new List<string> { userName },
                                msg,
                                title: "FHS – Cảnh báo hiện trường");

                            totalNotify++;

                            // delay giữa 2 notify để tránh FCM/relay bị choke
                            var delay = rnd.Next(minDelayMs, maxDelayMs);
                            await Task.Delay(delay);
                        }
                        catch (Exception ex)
                        {
                            recordOk = false;
                            errorRecord++;
                            _logger.LogError(ex,
                                "[SyncManagerNotifyExisFactory] Lỗi gửi notify cho EMPID={EmpId}", userName);

                            // Nếu 1 CONTx lỗi, vẫn tiếp tục sang CONT tiếp theo,
                            // nhưng KHÔNG set FLAG = 'Y' để có thể xử lý lại sau.
                        }
                    }

                    if (recordOk)
                    {
                        alert.FLAG = "Y";
                        successRecord++;
                    }
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "[SyncManagerNotifyExisFactory] OK {successRecord} record (FLAG=Y), skip {skipRecord}, error {errorRecord}, tổng notify gửi: {totalNotify}.",
                    successRecord, skipRecord, errorRecord, totalNotify);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SyncManagerNotifyExisFactory] Lỗi xử lý tổng thể.");
                // Nếu muốn log ra file giống SyncFoodOrder:
                // WriteErrorFiles(ex);
            }
        }


        public async Task SyncManagerNotifyExistFactoryXXX()
        {
            // Mỗi record: gửi tối đa 5 notify (CONT1..5) cho EMPID tương ứng.
            // Gửi xong (không lỗi throw ra ngoài) thì FLAG = "Y".
            // Lưu ý: 1 CONT = gửi đồng thời 2 nền tảng (Firebase + Note)
            const int minDelayMs = 500;   // delay tối thiểu giữa 2 notify
            const int maxDelayMs = 1000;  // delay tối đa (thêm jitter nhẹ)

            var rnd = new Random();

            try
            {
                // 1) Lấy tất cả dòng chưa gửi (FLAG != 'Y' hoặc NULL)
                var alerts = await _db.MnEntryAlerts
                    .Where(x => x.FLAG != "Y")
                    .OrderBy(x => x.Id)
                    .ToListAsync();

                if (alerts.Count == 0)
                {
                    _logger.LogInformation("[SyncManagerNotifyExisFactory] Không có cảnh báo nào mới.");
                    return;
                }

                // 2) Chuẩn bị map EMPID -> UserName (tạm coi EMPID = UserName)
                var empIds = alerts
                    .Select(a => a.EMPID)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var existedUsers = await _db.Users
                    .Where(u => empIds.Contains(u.UserName))
                    .Select(u => u.UserName)
                    .ToListAsync();

                var existedUserSet = new HashSet<string>(existedUsers, StringComparer.OrdinalIgnoreCase);

                int successRecord = 0;
                int skipRecord = 0;
                int errorRecord = 0;
                int totalNotify = 0;

                foreach (var alert in alerts)
                {
                    var userName = alert.EMPID?.Trim();
                    if (string.IsNullOrWhiteSpace(userName) || !existedUserSet.Contains(userName))
                    {
                        skipRecord++;
                        continue;
                    }

                    // gom các message theo từng CONTx
                    var messages = "";//new List<string>();
                    if (!string.IsNullOrWhiteSpace(alert.CONT1)) messages += (alert.CONT1);
                    if (!string.IsNullOrWhiteSpace(alert.CONT2)) messages += " " + (alert.CONT2);
                    if (!string.IsNullOrWhiteSpace(alert.CONT3)) messages += " " + (alert.CONT3);
                    if (!string.IsNullOrWhiteSpace(alert.CONT4)) messages += " " + (alert.CONT4);
                    if (!string.IsNullOrWhiteSpace(alert.CONT5)) messages += " " + (alert.CONT5);
                    var recordOk = true;
                    if (!string.IsNullOrWhiteSpace(messages))
                    {

                        try
                        {
                            // 1 CONT = gửi đồng thời 2 kênh
                            var firebaseTask = _firebase.SendBulkNotificationAsync(
                                new List<string> { userName },
                                messages,
                                title: "FHS – Cảnh báo"
                            );

                            var noteTask = SendNoteNotificationAsync(
                                userNames: new List<string> { userName },
                                title: "FHS – Cảnh báo",
                                body: messages,
                                description: messages,
                                type: "notify",
                                groupName: "FHS Team"
                            );

                            await Task.WhenAll(firebaseTask, noteTask);

                            totalNotify++;

                            // delay giữa 2 notify để tránh FCM/relay/API bị choke
                            var delay = rnd.Next(minDelayMs, maxDelayMs);
                            await Task.Delay(delay);
                        }
                        catch (Exception ex)
                        {
                            recordOk = false;
                            errorRecord++;

                            _logger.LogError(ex,
                                "[SyncManagerNotifyExisFactory] Lỗi gửi notify (Firebase/Note) cho EMPID={EmpId}", userName);

                            // Nếu 1 CONTx lỗi ở bất kỳ kênh nào -> vẫn tiếp tục CONT tiếp theo,
                            // nhưng KHÔNG set FLAG = 'Y' để có thể xử lý lại sau.
                        }
                    }
                    else
                    {
                        skipRecord++;
                    }



                    // foreach (var msg in messages)
                    // {
                    //     try
                    //     {
                    //         // 1 CONT = gửi đồng thời 2 kênh
                    //         var firebaseTask = _firebase.SendBulkNotificationAsync(
                    //             new List<string> { userName },
                    //             msg,
                    //             title: "FHS – Cảnh báo"
                    //         );

                    //         var noteTask = SendNoteNotificationAsync(
                    //             userNames: new List<string> { userName },
                    //             title: "FHS – Cảnh báo",
                    //             body: msg,
                    //             description: msg,
                    //             type: "notify",
                    //             groupName: "FHS Team"
                    //         );

                    //         await Task.WhenAll(firebaseTask, noteTask);

                    //         totalNotify++;

                    //         // delay giữa 2 notify để tránh FCM/relay/API bị choke
                    //         var delay = rnd.Next(minDelayMs, maxDelayMs);
                    //         await Task.Delay(delay);
                    //     }
                    //     catch (Exception ex)
                    //     {
                    //         recordOk = false;
                    //         errorRecord++;

                    //         _logger.LogError(ex,
                    //             "[SyncManagerNotifyExisFactory] Lỗi gửi notify (Firebase/Note) cho EMPID={EmpId}", userName);

                    //         // Nếu 1 CONTx lỗi ở bất kỳ kênh nào -> vẫn tiếp tục CONT tiếp theo,
                    //         // nhưng KHÔNG set FLAG = 'Y' để có thể xử lý lại sau.
                    //     }
                    // }

                    if (recordOk)
                    {
                        alert.FLAG = "Y";
                        successRecord++;
                    }
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "[SyncManagerNotifyExisFactory] OK {successRecord} record (FLAG=Y), skip {skipRecord}, error {errorRecord}, tổng notify gửi: {totalNotify}.",
                    successRecord, skipRecord, errorRecord, totalNotify);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SyncManagerNotifyExisFactory] Lỗi xử lý tổng thể.");
            }
        }

        public async Task SyncManagerNotifyExistFactory()
        {
            const int minDelayMs = 500;
            const int maxDelayMs = 1000;

            var rnd = new Random();

            try
            {
                var alerts = await _db.MnEntryAlerts
                    .Where(x => x.FLAG != "Y")
                    .OrderBy(x => x.Id)
                    .ToListAsync();

                if (alerts.Count == 0)
                {
                    _logger.LogInformation("[SyncManagerNotifyExistFactory] Không có cảnh báo nào mới.");
                    return;
                }

                // Lấy toàn bộ user tồn tại trong hệ thống
                var allUsers = await _db.Users
                    .Select(u => u.UserName)
                    .ToListAsync();

                var existedUserSet = new HashSet<string>(allUsers, StringComparer.OrdinalIgnoreCase);

                int successRecord = 0;
                int skipRecord = 0;
                int errorRecord = 0;
                int totalNotify = 0;

                foreach (var alert in alerts)
                {
                    // ================== LẤY DANH SÁCH USER NHẬN ==================
                    List<string> targetUsers = new List<string>();

                    if (!string.IsNullOrWhiteSpace(alert.EMPIDS))
                    {
                        var splitUsers = alert.EMPIDS
                            .Split(';', StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => x.Trim())
                            .Where(x => existedUserSet.Contains(x))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

                        targetUsers.AddRange(splitUsers);
                    }
                    else if (!string.IsNullOrWhiteSpace(alert.EMPID))
                    {
                        var single = alert.EMPID.Trim();
                        if (existedUserSet.Contains(single))
                            targetUsers.Add(single);
                    }

                    if (targetUsers.Count == 0)
                    {
                        skipRecord++;
                        continue;
                    }

                    // ================== GOM MESSAGE ==================
                    var messages = "";
                    if (!string.IsNullOrWhiteSpace(alert.CONT1)) messages += alert.CONT1;
                    if (!string.IsNullOrWhiteSpace(alert.CONT2)) messages += " " + alert.CONT2;
                    if (!string.IsNullOrWhiteSpace(alert.CONT3)) messages += " " + alert.CONT3;
                    if (!string.IsNullOrWhiteSpace(alert.CONT4)) messages += " " + alert.CONT4;
                    if (!string.IsNullOrWhiteSpace(alert.CONT5)) messages += " " + alert.CONT5;

                    if (string.IsNullOrWhiteSpace(messages))
                    {
                        skipRecord++;
                        continue;
                    }

                    var recordOk = true;

                    try
                    {
                        var firebaseTask = _firebase.SendBulkNotificationAsync(
                            targetUsers,
                            messages,
                            title: "FHS – Cảnh báo"
                        );

                        var noteTask = SendNoteNotificationAsync(
                            userNames: targetUsers,
                            title: "FHS – Cảnh báo",
                            body: messages,
                            description: messages,
                            type: "notify",
                            groupName: "FHS Team"
                        );

                        await Task.WhenAll(firebaseTask, noteTask);

                        totalNotify++;

                        var delay = rnd.Next(minDelayMs, maxDelayMs);
                        await Task.Delay(delay);
                    }
                    catch (Exception ex)
                    {
                        recordOk = false;
                        errorRecord++;

                        _logger.LogError(ex,
                            "[SyncManagerNotifyExistFactory] Lỗi gửi notify cho EMPIDS={EmpIds}",
                            alert.EMPIDS ?? alert.EMPID);
                    }

                    if (recordOk)
                    {
                        alert.FLAG = "Y";
                        successRecord++;
                    }
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "[SyncManagerNotifyExistFactory] OK {successRecord} record (FLAG=Y), skip {skipRecord}, error {errorRecord}, tổng notify gửi: {totalNotify}.",
                    successRecord, skipRecord, errorRecord, totalNotify);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SyncManagerNotifyExistFactory] Lỗi xử lý tổng thể.");
            }
        }
        private async Task SendNoteNotificationAsync(
            List<string> userNames,
            string title,
            string body,
            string description,
            string type,
            string groupName)
        {
            const string url = "https://www.fhs.com.tw/note/api/notifications/send-multiple";

            var payload = new
            {
                userNames,
                title,
                body,
                description,
                type,
                groupName
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var resp = await _httpClient.PostAsync(url, content);
            var respText = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"NOTE API returned {(int)resp.StatusCode} {resp.ReasonPhrase}. Body={respText}");
            }
        }



    }
}
