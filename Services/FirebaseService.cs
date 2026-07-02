using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody; // nếu không có cũng không sao
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using GsHoangAnh.Site; // để lấy AppSettings (FirebaseConfig nằm trong AppSettings)
using Microsoft.Extensions.DependencyInjection;
using Google.Apis.Auth.OAuth2;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace GsHoangAnh.Api.Services
{
    public class FirebaseService
    {
        // ===== Dependencies & config =====
        private readonly ApplicationDbContext _db;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly HttpClient _relayClient; // dùng endpoint relay "FcmRelay" trong Startup
        private readonly string _apiKey;          // từ AppSettings.FirebaseConfig.ApiKey
        private readonly string _senderId;        // từ AppSettings.FirebaseConfig.SenderId
        private readonly string _host;
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly IConfiguration _config;

        // Admin bỏ qua khi gửi
        private readonly HashSet<string> _admins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VNW0001248", "VNW0005272", "VNW0000014"
        };

        public FirebaseService(
            ApplicationDbContext db,
            IOptionsSnapshot<AppSettings> appSettings,
            IHttpContextAccessor httpContextAccessor,
            IHttpClientFactory httpClientFactory,
            IServiceScopeFactory scopeFactory,
            IConfiguration config)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _config = config ?? throw new ArgumentNullException(nameof(config));

            _apiKey = appSettings?.Value?.FirebaseConfig?.ApiKey;
            _senderId = appSettings?.Value?.FirebaseConfig?.SenderId;
            _host = httpContextAccessor?.HttpContext?.Request?.Host.Host ?? "unknown";

            _relayClient = _httpClientFactory.CreateClient("FcmRelay");
            _relayClient.Timeout = TimeSpan.FromSeconds(60);
        }

        // =====================================================================
        // =============== PUBLIC APIS USED BY OTHER PLACES =====================
        // =====================================================================

        #region Create DB notification + push per user (giữ chữ ký cũ)

        public async Task CreateNotificationAsync(
            string title,
            string content,
            string link,
            IEnumerable<int> userIds,
            int creatorId,
            NotificationType type = NotificationType.Normal,
            bool dontSendToCreator = true)
        {
            if (userIds == null) return;

            var targetUserIds = dontSendToCreator
                ? userIds.Where(id => id != creatorId).ToList()
                : userIds.Distinct().ToList();

            if (targetUserIds.Count == 0) return;

            // Lấy thông tin creator
            var creator = await _db.Users
                .Where(u => u.Id == creatorId)
                .Select(u => new { u.Id, u.UserName, u.Avatar, u.FullName, u.Email })
                .FirstOrDefaultAsync();

            if (creator == null)
            {
                creator = await _db.Users
                    .Select(u => new { u.Id, u.UserName, u.Avatar, u.FullName, u.Email })
                    .FirstOrDefaultAsync();
            }

            if (title == null) title = creator?.FullName ?? "FHS";

            // Lưu DB
            var notif = new Notification
            {
                UserId = creator?.Id ?? 0,
                CreateDate = DateTime.Now,
                Content = content,
                Link = link,
                Type = type,
                Users = targetUserIds
                    .Distinct()
                    .Select(id => new NotificationUser
                    {
                        UserId = id,
                        Status = NotificationStatus.New
                    }).ToList()
            };

            try
            {
                _db.Notifications.Add(notif);
                await _db.SaveChangesAsync();
            }
            catch
            {
                // nuốt lỗi DB để vẫn push tiếp
            }

            // Badge theo từng user
            var newCountList = await _db.Users
                .Where(u => targetUserIds.Contains(u.Id))
                .Select(u => new
                {
                    UserId = u.Id,
                    Count = u.Notifications.Count(n => n.Status == NotificationStatus.New)
                })
                .ToListAsync();

            // Lấy thiết bị đại diện trên mỗi user (thiết bị kết nối gần nhất)
            var devicesRaw = await _db.Devices
                .Where(d => targetUserIds.Contains(d.UserId))
                .OrderByDescending(d => d.LastConnection)
                .ToListAsync();

            var devicesPerUser = devicesRaw
                .GroupBy(d => d.UserId)
                .ToDictionary(g => g.Key, g => g.First());

            // Gửi thông báo theo từng user (badge riêng)
            foreach (var item in newCountList)
            {
                if (!devicesPerUser.TryGetValue(item.UserId, out var device)) continue;

                await PushNotificationV1Async(
                    new List<Device> { device },
                    new HttpV1Body
                    {
                        id = notif.Id.ToString(),
                        link = notif.Link,
                        image = creator?.Avatar,
                        title = title,
                        body = notif.Content,
                        date = notif.CreateDate.ToString("yyyy-MM-dd HH:mm:ss"),
                        username = creator?.UserName,
                        badge = item.Count.ToString()
                    });
            }
        }

        #endregion

        #region Push notification with rowData (giữ chữ ký cũ)

        public async Task PushNotificationAsync(IEnumerable<int> userIds, ClientNotification rowData)
        {
            await PushNotificationAsync(userIds, rowData?.Title ?? "FHS", rowData?.Content ?? "", rowData);
        }

        public async Task PushNotificationAsync(IEnumerable<int> userIds, object rowData)
        {
            await PushNotificationAsync(userIds, "FHS", "", rowData);
        }

        public async Task PushNotificationAsync(IEnumerable<int> userIds, string title, string body, object rowData)
        {
            if (userIds == null) return;

            var devicesRaw = await _db.Devices
                .Where(d => userIds.Contains(d.UserId))
                .OrderByDescending(d => d.LastConnection)
                .ToListAsync();

            var devices = devicesRaw
                .GroupBy(d => d.UserId)
                .Select(g => g.First())
                .ToList();

            await PushNotificationAsync(devices, title, body, rowData);
        }

        public async Task PushNotificationAsync(List<Device> devices, ClientNotification rowData)
        {
            await PushNotificationAsync(devices, rowData?.Title ?? "FHS", rowData?.Content ?? "", rowData);
        }

        public async Task PushNotificationAsync(List<Device> devices, string title, string body, object rowData)
        {
            if (devices == null || devices.Count == 0) return;

            // Expo
            var expoTokens = devices
                .Where(d => d.IsExpoToken && !string.IsNullOrWhiteSpace(d.Token))
                .Select(d => d.Token)
                .Distinct()
                .ToList();

            // Web Push qua FCM (browser)
            var webTokens = devices
                .Where(d => d.Type == DeviceType.WebBrowser && !string.IsNullOrWhiteSpace(d.Token))
                .Select(d => d.Token)
                .Distinct()
                .ToList();

            if (expoTokens.Any())
            {
                var payload = expoTokens.Select(id => new
                {
                    to = id,
                    title,
                    body,
                    data = rowData
                });
                await ExpoSendAsync(payload);
            }

            if (webTokens.Any())
            {
                var webPayload = new
                {
                    collapse_key = "gs-web",
                    data = rowData,
                    delay_while_idle = true,
                    registration_ids = webTokens.ToArray()
                };
                await FcmSendAsync(webPayload);
            }
        }

        #endregion

        #region PushNotificationV1/V2 + helper (giữ chữ ký cũ)

        public async Task PushNotificationV1Async(IEnumerable<int> userIds, HttpV1Body body)
        {
            if (userIds == null) return;

            var devicesRaw = await _db.Devices
                .Where(d => userIds.Contains(d.UserId))
                .OrderByDescending(d => d.LastConnection)
                .ToListAsync();

            var devices = devicesRaw
                .GroupBy(d => d.UserId)
                .Select(g => g.First())
                .ToList();

            await PushNotificationV1Async(devices, body);
        }

        public Task PushNotificationV1Async(List<Device> devices, HttpV1Body data)
        {
            // LẤY 1 THIẾT BỊ MỚI NHẤT / USER và CHỈ Android|iOS & !Disabled
            var tokens = devices
                .Where(d => (d.Type == DeviceType.Android || d.Type == DeviceType.Ios)
                            && !string.IsNullOrWhiteSpace(d.Token)
                            && !d.Disabled)
                .GroupBy(d => d.UserId)
                .Select(g => g.OrderByDescending(x => x.LastConnection).First().Token)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct()
                .ToList();

            const int batchSize = 50;
            const int maxConcurrency = 8;
            var semaphore = new SemaphoreSlim(maxConcurrency);

            async Task SendOne(string token)
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var formBody = new Dictionary<string, string>
                    {
                        ["title"] = data.title ?? "FHS",
                        ["body"] = data.body ?? "",
                        ["token"] = token,
                        ["badge"] = data.badge ?? "0",
                        ["link"] = data.link ?? "",
                        ["other"] = data.link ?? "",
                        ["tag"] = Guid.NewGuid().ToString(),
                        ["sound"] = "default"
                    };

                    var result = await FcmSendV2AsyncReturn(formBody).ConfigureAwait(false);
                    if (!result.Success && !string.IsNullOrEmpty(result.Error))
                    {
                        if (result.Error == "NotRegistered" ||
                            result.Error == "InvalidRegistration" ||
                            result.Error == "MismatchSenderId")
                        {
                            await DeactivateBadTokenAsync(result.Token, result.Error).ConfigureAwait(false);
                        }
                        else
                        {
                            Console.WriteLine($"⚠️ Push fail {result.Error} for token {result.Token}");
                        }
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            }

            return Task.Run(async () =>
            {
                for (int i = 0; i < tokens.Count; i += batchSize)
                {
                    var batch = tokens.Skip(i).Take(batchSize).Select(SendOne).ToList();
                    await Task.WhenAll(batch).ConfigureAwait(false);

                    if (i + batchSize < tokens.Count)
                        await Task.Delay(1000).ConfigureAwait(false);
                }
            });
        }
        public Task PushNotificationV1AsyncV20250926(List<Device> devices, HttpV1Body data)
        {
            // var tokens = devices
            //     .Where(d => (d.Type == DeviceType.Android || d.Type == DeviceType.Ios) && !string.IsNullOrWhiteSpace(d.Token))
            //     .Select(d => d.Token)
            //     .Distinct()
            //     .ToList();
            var tokens = devices
    .GroupBy(d => d.UserId)
    .Select(g => g.OrderByDescending(x => x.LastConnection).First().Token)
    .Where(t => !string.IsNullOrWhiteSpace(t))
    .Distinct()
    .ToList();

            const int batchSize = 50;
            const int maxConcurrency = 8;
            var semaphore = new SemaphoreSlim(maxConcurrency);

            async Task SendOne(string token)
            {
                await semaphore.WaitAsync().ConfigureAwait(false);
                try
                {
                    var formBody = new Dictionary<string, string>
                    {
                        ["title"] = data.title ?? "FHS",
                        ["body"] = data.body ?? "",
                        ["token"] = token,
                        ["badge"] = data.badge ?? "0",
                        ["link"] = data.link ?? "",
                        ["other"] = data.link ?? "",
                        ["tag"] = Guid.NewGuid().ToString(),
                        ["sound"] = "default" // đảm bảo iOS có âm
                    };

                    await FcmSendV2Async(formBody).ConfigureAwait(false);
                }
                finally
                {
                    semaphore.Release();
                }
            }

            return Task.Run(async () =>
            {
                for (int i = 0; i < tokens.Count; i += batchSize)
                {
                    var batch = tokens.Skip(i).Take(batchSize).Select(SendOne).ToList();
                    await Task.WhenAll(batch).ConfigureAwait(false);

                    if (i + batchSize < tokens.Count)
                        await Task.Delay(1000).ConfigureAwait(false);
                }
            });
        }

        public Task PushNotificationV2Async(List<Device> devices, HttpV1Body data)
        {
            // Gửi tương tự V1 nhưng vẫn qua relay
            return PushNotificationV1Async(devices, data);
        }

        #endregion

        #region Gửi nhiều nội dung theo từng username (NOTIFY MULTI)

        public async Task PushMultipleNotificationsAsync(List<NotifyDto> notifies, int maxConcurrency = 50)
        {
            if (notifies == null || notifies.Count == 0) return;

            const int batchSize = 100;
            int totalBatches = (int)Math.Ceiling((double)notifies.Count / batchSize);

            for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
            {
                var currentBatch = notifies.Skip(batchIndex * batchSize).Take(batchSize).ToList();

                var userNames = currentBatch.Select(n => n.UserName).Distinct().ToList();

                var users = await _db.Users
                    .Where(u => userNames.Contains(u.UserName))
                    .Select(u => new { u.Id, u.UserName })
                    .ToListAsync();

                var userMap = users.ToDictionary(u => u.UserName, u => u.Id);
                var userIds = users.Select(u => u.Id).ToList();

                var devicesRaw = await _db.Devices
                    .Where(d => userIds.Contains(d.UserId))
                    .ToListAsync();

                var deviceMap = devicesRaw
                    .GroupBy(d => d.UserId)
                    .ToDictionary(g => g.Key, g => g
                        .OrderByDescending(x => x.LastConnection)
                        .ToList());

                var tasks = new List<Task>();
                using var semaphore = new SemaphoreSlim(maxConcurrency);

                foreach (var notify in currentBatch)
                {
                    if (!userMap.TryGetValue(notify.UserName, out int userId)) continue;
                    if (!deviceMap.TryGetValue(userId, out var userDevices)) continue;

                    var context = new NotifyRetryContext
                    {
                        Notify = notify,
                        Devices = userDevices
                    };

                    tasks.Add(Task.Run(async () =>
                    {
                        await semaphore.WaitAsync();
                        try
                        {
                            await SendNotificationWithRetryAsync(context);
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }));
                }

                await Task.WhenAll(tasks);
            }
        }

        private async Task SendNotificationWithRetryAsync(NotifyRetryContext context, int maxRetry = 3, string link = "notify")
        {
            var data = new HttpV1Body
            {
                title = "FHS",
                body = context.Notify.Body,
                badge = "2",
                link = link
            };

            while (context.RetryCount < maxRetry)
            {
                try
                {
                    await PushNotificationV2Async(context.Devices, data);
                    return;
                }
                catch (HttpRequestException)
                {
                    context.RetryCount++;
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Lỗi gửi tới {context.Notify.UserName}: {ex.Message}");
                    return;
                }
            }
        }

        private class NotifyRetryContext
        {
            public NotifyDto Notify { get; set; }
            public List<Device> Devices { get; set; }
            public int RetryCount { get; set; } = 0;
        }

        #endregion

        #region API tiện ích gửi hàng loạt theo username (batch → relay)

        public async Task SendBulkNotificationV2AsyncV20250926(
            List<string> allUserNames,
            string title,
            string body,
            string link = null,
            int badge = 0)
        {
            if (allUserNames == null || allUserNames.Count == 0) return;

            const int batchSize = 50;
            const int maxConcurrentRequests = 10;
            var semaphore = new SemaphoreSlim(maxConcurrentRequests);

            var users = await _db.Users
                .Where(u => allUserNames.Contains(u.UserName))
                .Select(u => u.Id)
                .ToListAsync();

            var devices = await _db.Devices
                .Where(d => users.Contains(d.UserId))
                .ToListAsync();

            // var tokens = devices
            //     .Where(d => !string.IsNullOrWhiteSpace(d.Token) &&
            //                 (d.Type == DeviceType.Android || d.Type == DeviceType.Ios))
            //     .Select(d => d.Token)
            //     .Distinct()
            //     .ToList();

            var tokens = devices
.GroupBy(d => d.UserId)
.Select(g => g.OrderByDescending(x => x.LastConnection).First().Token)
.Where(t => !string.IsNullOrWhiteSpace(t))
.Distinct()
.ToList();

            var totalBatches = (int)Math.Ceiling((double)tokens.Count / batchSize);

            for (int i = 0; i < totalBatches; i++)
            {
                var currentBatch = tokens.Skip(i * batchSize).Take(batchSize).ToList();

                var tasks = currentBatch.Select(async token =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        var formBody = new Dictionary<string, string>
                        {
                            { "title", title ?? "FHS" },
                            { "body", body ?? "" },
                            { "token", token },
                            { "badge", badge.ToString() },
                            { "link", link ?? "" },
                            { "other", link ?? "" },
                            { "tag", Guid.NewGuid().ToString() },
                            { "sound", "default" } // iOS chuông
                        };

                        await FcmSendV2Async(formBody);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ FCM push failed: {ex.Message}");
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);
                await Task.Delay(1500);
            }
        }

        public async Task SendBulkNotificationAsync(List<string> userNames, string content, string title = "FHS", int maxRetry = 3)
        {
            if (userNames == null || userNames.Count == 0) return;

            var userDevices = _db.Devices
                .Include(d => d.User)
                .Where(d =>
                    userNames.Contains(d.User.UserName) &&
                    (d.Type == DeviceType.Android || d.Type == DeviceType.Ios) &&
                    !string.IsNullOrWhiteSpace(d.Token) &&
                    !d.Disabled)
                .AsEnumerable()
                .GroupBy(d => d.User.UserName)
                .Select(g => g.OrderByDescending(d => d.LastConnection).FirstOrDefault())
                .Where(d => d != null)
                .ToList();

            var contexts = userDevices.Select(d => new NotifyRetryContext
            {
                Devices = new List<Device> { d },
                Notify = new NotifyDto { UserName = d.User.UserName, Body = content }
            }).ToList();

            var tasks = contexts.Select(ctx => SendNotificationWithRetryAsync(ctx, maxRetry, "edu10"));
            await Task.WhenAll(tasks);
        }

        #endregion

        #region Background jobs: NotifyAuto / NotifyPhoneAuto / NotifyAndNote10Edu

        public async Task NotifyAuto()
        {
            try
            {
                await CheckManagerSendDepartment();
                await CheckSendNoteReceives();
                await CheckIncidentRpChecks();
            }
            catch
            {
                // nuốt lỗi để background không dừng
            }
        }

        public Task NotifyPhoneAuto() => AutoSendNotifyPhoneIncidentEveryTwoHour();

        private async Task AutoSendNotifyPhoneIncidentEveryTwoHour()
        {
            var sends = _db.IncidentRpChecks
                .Where(t => t.Status == IncidentStatus.Pending)
                .Select(t => t.Checker)
                .Distinct()
                .ToList();

            if (!sends.Any()) return;

            var notifyUsers = _db.Users.Where(t => sends.Contains(t.UserName));
            await CreateNotificationAsync(
                "報案單",
                "你有一張報案單需要立即處理",
                "incident",
                notifyUsers.Select(t => t.Id).Distinct().ToArray(),
                0);
        }

        public async Task NotifyAndNote10Edu()
        {
            try
            {
                var today = DateTime.Now.Date;

                var forms = await _db.HrEdu10s
                    .AsNoTracking()
                    .Where(t => string.IsNullOrWhiteSpace(t.Members) || t.CreateDate.Date >= today.AddDays(-8))
                    //.Where(t => t.Code.Contains("A7"))
                    .Select(t => new { t.Code, t.Members })
                    .ToListAsync();

                if (!forms.Any()) return;

                var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var f in forms)
                {
                    var parts = f.Code?.Split('-');
                    if (parts == null || parts.Length < 2) continue;

                    var codePart = parts[1]?.Trim();
                    if (string.IsNullOrEmpty(codePart)) continue;

                    var departCode = codePart + "0";
                    if (string.Equals(departCode, "ALL0", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var signedList = !string.IsNullOrWhiteSpace(f.Members)
                        ? f.Members.Split(';', StringSplitOptions.RemoveEmptyEntries)
                                   .Select(s => s.Trim())
                                   .Where(s => !string.IsNullOrEmpty(s))
                                   .Select(s => s.Length >= 10 ? s.Substring(0, 10) : s)
                                   .Distinct(StringComparer.OrdinalIgnoreCase)
                                   .ToList()
                        : new List<string>();

                    IQueryable<ApplicationUser> q = _db.Users.AsNoTracking()
                        .Where(u =>
                            u.UserName.StartsWith("VNW") &&
                            u.Status == IdentityStatus.Active &&
                            !_admins.Contains(u.UserName) &&
                            !string.IsNullOrEmpty(u.DepartmentCode) &&
                            !signedList.Contains(u.UserName));

                    var formPrefix = parts[0]?.Trim().ToUpper();

                    if (formPrefix == "CLG")
                    {
                        var depPrefix3 = codePart.Length >= 3 ? codePart.Substring(0, 3) : codePart;
                        q = q.Where(u => u.DepartmentCode == depPrefix3); // Tìm kiếm mã phòng ban GIỐNG (bằng) với mã vừa cắt
                    }
                    else if (departCode.Length >= 3 && departCode[2] == '0')
                    {
                        var depPrefix2 = departCode.Substring(0, 2);
                        q = q.Where(u => u.DepartmentCode.Substring(0, 2) == depPrefix2);
                    }
                    else
                    {
                        q = q.Where(u => u.DepartmentCode == departCode);
                    }

                    var userNames = await q.Select(u => u.UserName).ToListAsync();
                    foreach (var u in userNames) targets.Add(u);
                }

                if (targets.Count == 0) return;

                var list = targets.ToList();
                var rnd = new Random();
                const int batchSize = 100;

                for (int i = 0; i < list.Count; i += batchSize)
                {
                    var batch = list.Skip(i).Take(batchSize).ToList();
                    try
                    {
                        await SendBulkNotificationV2Async(
                            batch,
                            "FHS",
                            "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。"
                        );
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("❌ Error FCM detail: " + e.Message);
                    }

                    if (i + batchSize < list.Count)
                        await Task.Delay(rnd.Next(1000, 3000));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Lỗi NotifyAndNote10Edu: " + ex.Message);
            }
        }

        #endregion

        #region Các checker/NOTE gửi email nội bộ

        private async Task CheckManagerSendDepartment()
        {
            var sends = new List<string>();
            var sendSupervisors = _db.ManagerSends
                .Where(t => t.Status == ManagerStatus.WaitSign || t.Status == ManagerStatus.Pending)
                .Select(t => t.Supervisor)
                .Distinct()
                .ToList();
            if (sendSupervisors.Any()) sends.AddRange(sendSupervisors);

            var sendCreators = _db.ManagerSends
                .Where(t => t.Status == ManagerStatus.Censorship)
                .Select(t => t.Creator)
                .Distinct()
                .ToList();
            if (sendCreators.Any()) sends.AddRange(sendCreators);

            try
            {
                if (sends.Any())
                {
                    string to = string.Join(",", sends.Select(t => t + "@vnfpg"));
                    string content = "請您點下列連結進入系統以處理您的待辦事項<br/><a href='https://www.fhs.com.tw/fhs_vn/manager-send' target='_blank'>https://www.fhs.com.tw/fhs_vn/manager-send</a>";

                    var html = $"<html style='width:100%; height:100%; margin:0; padding:0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;'>{content}</body></html>";
                    var data = new BodyFhsNote
                    {
                        To = to,
                        Subject = "請處理您的待辦事項（FHSVN-郵件寄件作業）",
                        Content = html
                    };
                    var note = new FhsNoteService(_db, null, null);
                    await note.SendNoteAsync(data);
                }
            }
            catch { }
        }

        private async Task CheckSendNoteReceives()
        {
            var sends = _db.ManagerReceives
                .Where(t => t.Status == ExpressStatus.Pending || t.Status == ExpressStatus.Confirmed)
                .Select(t => t.Receiver)
                .Distinct()
                .ToList();

            try
            {
                if (sends.Any())
                {
                    string to = string.Join(",", sends.Select(t => t + "@vnfpg"));
                    string content = "CẢNH BÁO: Xin hãy truy cập FHS-VN để xác nhận bưu kiện nhận của bạn. <br/>Nếu quá hạn bạn vẫn không xác nhận, chúng tôi sẽ tổng hợp gửi về bộ phận của bạn!";

                    var html = $"<html style='width:100%; height:100%; margin:0; padding:0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;'>{content}</body></html>";
                    var data = new BodyFhsNote
                    {
                        To = to,
                        Subject = "請處理您的待辦車項（FHSVN-郵件收件作業）",
                        Content = html
                    };
                    var note = new FhsNoteService(_db, null, null);
                    await note.SendNoteAsync(data);
                }
            }
            catch { }
        }

        private async Task CheckIncidentRpChecks()
        {
            var sends = _db.IncidentRpChecks.Where(t => t.Status == IncidentStatus.Pending).ToList();
            try
            {
                if (sends.Any())
                {
                    string to = string.Join(",", sends.Select(t => t.Checker).Distinct().Select(t => t + "@vnfpg"));
                    string content = "您在<b>FHS-VN</b>应用程序上有一个報案單需要确认，<br/>请尽快登录APP检查该单据，然后点击核准按钮进行确认。<br/>谢谢！";

                    var html = $"<html style='width:100%; height:100%; margin:0; padding:0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;'>{content}</body></html>";
                    var data = new BodyFhsNote
                    {
                        To = to,
                        Subject = "FHSVN-報案單",
                        Content = html
                    };
                    var note = new FhsNoteService(_db, null, null);
                    await note.SendNoteAsync(data);

                    // Thông báo định kỳ cho quản lý mỗi 3 ngày
                    try
                    {
                        DateTime today = DateTime.Now;
                        var filtered = sends
                            .Where(s => (today - s.DateOfForm).TotalDays >= 0 &&
                                        (today - s.DateOfForm).TotalDays % 3 == 0)
                            .ToList();

                        if (filtered.Any())
                        {
                            var users = FormatNotifyNoteIncident(filtered.Select(t => t.Checker).Distinct().ToList());
                            foreach (var u in users)
                            {
                                string toNotes = "";
                                if (!string.IsNullOrWhiteSpace(u.Manager))
                                    toNotes = string.Join(",", u.Manager.Split(';').Select(x => x + "@vnfpg"));
                                if (!string.IsNullOrWhiteSpace(u.ManagerSenior))
                                    toNotes = string.IsNullOrWhiteSpace(toNotes)
                                        ? string.Join(",", u.ManagerSenior.Split(';').Select(x => x + "@vnfpg"))
                                        : toNotes + "," + string.Join(",", u.ManagerSenior.Split(';').Select(x => x + "@vnfpg"));

                                if (!string.IsNullOrWhiteSpace(toNotes))
                                {
                                    string content1 = $"FHS-VN系統警告，員工{u.UserName}在APP上有未處理的報案單。請及時登入FHS-VN APP處理。<br/>如需協助，請聯繫：1504（Hoang Anh）。<br/>谢谢！";

                                    var html1 = $"<html style='width:100%; height:100%; margin:0; padding:0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;'>{content1}</body></html>";
                                    var data1 = new BodyFhsNote
                                    {
                                        To = toNotes,
                                        Subject = "FHSVN-報案單",
                                        Content = html1
                                    };
                                    var note1 = new FhsNoteService(_db, null, null);
                                    await note1.SendNoteAsync(data1);
                                    await Task.Delay(3000);
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        public IEnumerable<NotifyNoteIncidentBody> FormatNotifyNoteIncident(List<string> userNames)
        {
            var dt = new DataTable();
            string joined = string.Join(",", userNames ?? new List<string>());

            string sql = @"
                WITH FilteredUsers AS (
                    SELECT *
                    FROM Users
                    WHERE ',' + @userNames + ',' LIKE '%,' + UserName + ',%'
                )
                SELECT 
                    U.UserName, 
                    U.DepartmentCode, 
                    D.Code, 
                    D.ManagerSeniors, 
                    D.Managers
                FROM FilteredUsers U
                JOIN DepartFormosa D
                    ON LEFT(U.DepartmentCode, 2) = LEFT(D.Code, 2)
                WHERE NOT (D.ManagerSeniors IS NULL AND D.Managers IS NULL);";

            using (var con = new SqlConnection(_db.connectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@userNames", joined);
                cmd.CommandTimeout = 60;
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            // Tránh dùng DataRow.Field<T> (không cần System.Data.DataSetExtensions)
            return dt.Rows.OfType<DataRow>().Select(dr => new NotifyNoteIncidentBody
            {
                UserName = Convert.ToString(dr["UserName"]),
                Manager = Convert.ToString(dr["Managers"]),
                ManagerSenior = Convert.ToString(dr["ManagerSeniors"])
            });
        }

        #endregion

        #region NotifyTest (để controller gọi test nhanh)

        public async Task NotifyTest(string userName = "")
        {
            var memberSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "VNW0014502"
            };
            if (!string.IsNullOrWhiteSpace(userName)) memberSet.Add(userName);

            await SendBulkNotificationV2Async(
                memberSet.ToList(),
                "FHS",
                "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。"
            );
        }

        public async Task NotifyTest(List<string> allUserNames, string title, string content)
        {
            await SendBulkNotificationV2Async(allUserNames ?? new List<string>(), title, content);
        }

        #endregion

        // =====================================================================
        // ========================== LOW-LEVEL SEND ============================
        // =====================================================================

        private async Task FcmSendAsync(object data)
        {
            // Gửi thẳng FCM (web/browser) qua JSON
            if (string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_senderId)) return;

            var json = JsonConvert.SerializeObject(data);
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://fcm.googleapis.com/fcm/send");
            req.Headers.TryAddWithoutValidation("Authorization", $"key={_apiKey}");
            req.Headers.TryAddWithoutValidation("Sender", $"id={_senderId}");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = _httpClientFactory.CreateClient("FcmRelay");
            using var res = await client.SendAsync(req).ConfigureAwait(false);
            // Không throw để tránh gián đoạn pipeline
        }

        private async Task ExpoSendAsync(object data)
        {
            var json = JsonConvert.SerializeObject(data);
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://exp.host/--/api/v2/push/send");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = _httpClientFactory.CreateClient("FcmRelay");
            using var res = await client.SendAsync(req).ConfigureAwait(false);
        }

        /// <summary>
        /// Gửi qua relay fhs-vn.web.app/api/send (FormUrlEncodedContent) + Exponential backoff
        /// </summary>
        private async Task FcmSendV2Async(Dictionary<string, string> data)
        {
            if (string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_senderId))
                return;

            int[] backoffs = { 200, 400, 800, 1600, 3200 };

            for (int attempt = 0; attempt < backoffs.Length; attempt++)
            {
                try
                {
                    using (var content = new FormUrlEncodedContent(data))
                    {
                        // relay endpoint
                        var response = await _relayClient.PostAsync("https://fhs-vn.web.app/api/send", content)
                                                         .ConfigureAwait(false);
                        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                        int code = (int)response.StatusCode;
                        if (code == 429 || code == 408 || code >= 500)
                        {
                            await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                            continue;
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            Console.WriteLine($"❌ FCM {response.StatusCode}: {body}");
                        }
                        return;
                    }
                }
                catch (TaskCanceledException)
                {
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"⚠️ HttpRequestException: {ex.Message}, retry...");
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
            }
        }

        // Kết quả trả về sau khi gửi 1 token
        private class FcmPushResult
        {
            public string Token { get; set; }
            public bool Success { get; set; }
            public string Error { get; set; }

            public FcmPushResult(string token, bool success, string error)
            {
                Token = token;
                Success = success;
                Error = error;
            }
        }

        // Map lỗi từ body + HTTP status của FCM
        private static string MapFcmHttpError(string body, int? httpStatus = null)
        {
            if (!string.IsNullOrEmpty(body))
            {
                var low = body.ToLowerInvariant();
                if (low.Contains("requested entity was not found") || low.Contains("notregistered") || low.Contains("unregistered"))
                    return "NotRegistered";
                if (low.Contains("invalidregistration") || low.Contains("invalid_registration"))
                    return "InvalidRegistration";
                if (low.Contains("mismatchsenderid") || low.Contains("mismatch sender id"))
                    return "MismatchSenderId";
            }
            // ❗Không tự coi 404 là NotRegistered nếu body không xác nhận
            if (httpStatus == 404) return null;
            return null;
        }

        /// <summary>
        /// Gửi 1 token qua relay https://fhs-vn.web.app/api/send.
        /// Nếu relay down hoặc timeout → fallback gửi trực tiếp FCM Legacy.
        /// </summary>
        private async Task<FcmPushResult> FcmSendV2AsyncReturnV20250930(Dictionary<string, string> data)
        {
            string token = data.ContainsKey("token") ? data["token"] : null;
            if (string.IsNullOrWhiteSpace(token))
                return new FcmPushResult(null, false, "MissingToken");

            if (string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_senderId))
                return new FcmPushResult(token, false, "MissingApiKeyOrSenderId");

            int[] backoffs = { 200, 400, 800, 1600, 3200 };

            // Nếu circuit breaker đang mở → bỏ relay, gửi thẳng FCM
            if (RelayOpen())
            {
                return await SendDirectToFcmLegacyAsync(
                    token,
                    data.ContainsKey("title") ? data["title"] : "FHS",
                    data.ContainsKey("body") ? data["body"] : "",
                    data.ContainsKey("link") ? data["link"] : "",
                    data.ContainsKey("badge") ? data["badge"] : "0"
                ).ConfigureAwait(false);
            }

            for (int attempt = 0; attempt < backoffs.Length; attempt++)
            {
                try
                {
                    using (var content = new FormUrlEncodedContent(data))
                    using (var res = await _relayClient.PostAsync("https://fhs-vn.web.app/api/send", content)
                                                       .ConfigureAwait(false))
                    {
                        var body = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

                        if (res.IsSuccessStatusCode)
                        {
                            RelayReportSuccess();

                            try
                            {
                                dynamic obj = JsonConvert.DeserializeObject(body);
                                var results = obj != null ? obj.results : null;
                                if (results != null && results.Count > 0)
                                {
                                    var r0 = results[0];
                                    string err = r0 != null ? (string)r0.error : null;
                                    if (!string.IsNullOrEmpty(err))
                                        return new FcmPushResult(token, false, err);
                                }
                            }
                            catch
                            {
                                // parse lỗi → coi như OK nếu 2xx
                            }

                            return new FcmPushResult(token, true, null);
                        }

                        // HTTP lỗi
                        int code = (int)res.StatusCode;
                        if (code == 429 || code == 408 || code >= 500)
                        {
                            RelayReportFailure();
                            await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                            continue;
                        }

                        // var mapped = MapFcmHttpError(body);
                        // return new FcmPushResult(token, false, mapped ?? res.StatusCode.ToString());
                        var mapped = MapFcmHttpError(body, (int)res.StatusCode);
                        return new FcmPushResult(token, false, mapped ?? res.StatusCode.ToString());
                    }
                }
                catch (TaskCanceledException)
                {
                    RelayReportFailure();
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
                catch (HttpRequestException ex)
                {
                    RelayReportFailure();
                    Console.WriteLine($"⚠️ HttpRequestException: {ex.Message}, retry...");
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
            }

            // Sau khi thử relay thất bại → fallback gửi FCM v1 (chuẩn)
            try
            {
                var ok = await SendFcmV1Async(
                    token,
                    data.ContainsKey("title") ? data["title"] : "FHS",
                    data.ContainsKey("body") ? data["body"] : "",
                    data.ContainsKey("link") ? data["link"] : "",
                    data.ContainsKey("badge") ? data["badge"] : "0"
                ).ConfigureAwait(false);

                return new FcmPushResult(token, ok, ok ? null : "V1SendFailed");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fallback FCM v1 failed: {ex.Message}");
                return new FcmPushResult(token, false, "TimeoutOrNetwork");
            }
        }

        private async Task<FcmPushResult> FcmSendV2AsyncReturn(Dictionary<string, string> data)
        {
            // Lấy token
            if (!data.TryGetValue("token", out var token) || string.IsNullOrWhiteSpace(token))
                return new FcmPushResult(null, false, "MissingToken");

            // Gửi THẲNG FCM v1 (bỏ relay)
            try
            {
                var ok = await SendFcmV1Async(
                    token,
                    data.TryGetValue("title", out var t) ? t : "FHS",
                    data.TryGetValue("body", out var b) ? b : "",
                    data.TryGetValue("link", out var l) ? l : "",
                    data.TryGetValue("badge", out var badge) ? badge : "0"
                ).ConfigureAwait(false);

                return new FcmPushResult(token, ok, ok ? null : "V1SendFailed");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ FCM v1 send failed: {ex.Message}");
                return new FcmPushResult(token, false, "V1Exception");
            }
        }

        /// <summary>
        /// Gửi 1 token qua relay "https://fhs-vn.web.app/api/send" (FormUrlEncodedContent)
        /// Có exponential backoff và TRẢ VỀ kết quả để xử lý token chết
        /// </summary>
        private async Task<FcmPushResult> FcmSendV2AsyncReturnV20250926(Dictionary<string, string> data)
        {
            string token = null;
            data.TryGetValue("token", out token);

            if (string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_senderId))
                return new FcmPushResult(token, false, "MissingApiKeyOrSenderId");

            int[] backoffs = { 200, 400, 800, 1600, 3200 };

            for (int attempt = 0; attempt < backoffs.Length; attempt++)
            {
                try
                {
                    using (var content = new FormUrlEncodedContent(data))
                    using (var res = await _relayClient.PostAsync("https://fhs-vn.web.app/api/send", content)
                                                       .ConfigureAwait(false))
                    {
                        var body = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

                        if (res.IsSuccessStatusCode)
                        {
                            // Thử parse như FCM legacy: { results: [ {message_id: "..."} ] } hoặc { results: [ { error: "NotRegistered"} ] }
                            try
                            {
                                dynamic obj = JsonConvert.DeserializeObject(body);
                                var results = obj != null ? obj.results : null;
                                if (results != null && results.Count > 0)
                                {
                                    var r0 = results[0];
                                    string err = r0 != null ? (string)r0.error : null;
                                    if (!string.IsNullOrEmpty(err))
                                        return new FcmPushResult(token, false, err);
                                    return new FcmPushResult(token, true, null);
                                }
                            }
                            catch
                            {
                                // Không parse được → coi như OK nếu HTTP 2xx
                            }
                            return new FcmPushResult(token, true, null);
                        }

                        int code = (int)res.StatusCode;
                        if (code == 429 || code == 408 || code >= 500)
                        {
                            await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                            continue;
                        }

                        var mapped = MapFcmHttpError(body);
                        return new FcmPushResult(token, false, mapped ?? res.StatusCode.ToString());
                    }
                }
                catch (TaskCanceledException)
                {
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"⚠️ HttpRequestException: {ex.Message}, retry...");
                    await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
                }
            }

            return new FcmPushResult(token, false, "TimeoutOrNetwork");
        }


        //Hàm DeactivateBadTokenAsync để disable token ngay khi FCM báo NotRegistered/InvalidRegistration/MismatchSenderId.

        //Thay thế toàn bộ nội dung hàm SendBulkNotificationV2Async hiện tại bằng bản dưới (giữ cùng tên/hàm public).

        // Vô hiệu hoá token lỗi — dùng DbContext MỚI để tránh xung đột song song
        private async Task DeactivateBadTokenAsync(string token, string reason)
        {
            if (string.IsNullOrWhiteSpace(token)) return;

            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var db2 = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    var devs = await db2.Devices
                        .Where(d => d.Token == token && !d.Disabled)
                        .ToListAsync();

                    if (devs.Count == 0) return;

                    foreach (var d in devs)
                    {
                        d.Disabled = true;
                        // d.Note = $"Auto-disabled: {reason} @ {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                    }

                    await db2.SaveChangesAsync();
                }

                Console.WriteLine($"🔕 Disabled token: {token} ({reason})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ DeactivateBadToken failed: {ex.Message}");
            }
        }

        public async Task SendBulkNotificationV2Async(
            List<string> allUserNames,
            string title,
            string body,
            string link = null,
            int badge = 0)
        {
            if (allUserNames == null || allUserNames.Count == 0) return;

            const int batchSize = 50;
            const int maxConcurrentRequests = 10;
            var semaphore = new SemaphoreSlim(maxConcurrentRequests);
            var rnd = new Random();

            var userIds = await _db.Users
                .Where(u => allUserNames.Contains(u.UserName))
                .Select(u => u.Id)
                .ToListAsync();

            var devices = await _db.Devices
                .Where(d => userIds.Contains(d.UserId) &&
                            !string.IsNullOrWhiteSpace(d.Token)
                            //&& !d.Disabled &&
                            //(d.Type == DeviceType.Android || d.Type == DeviceType.Ios)
                            )
                .OrderByDescending(d => d.LastConnection)
                .ToListAsync();

            // Gửi cho *tất cả* token còn active của user (tăng khả năng nhận). Muốn chỉ 1 token/user → group rồi FirstOrDefault().
            // var tokens = devices
            //     .Select(d => d.Token)
            //     .Distinct()
            //     .ToList();
            var tokens = devices
    .GroupBy(d => d.UserId)
    .Select(g => g.OrderByDescending(x => x.LastConnection).First().Token)
    .Where(t => !string.IsNullOrWhiteSpace(t))
    .Distinct()
    .ToList();

            int totalBatches = (int)Math.Ceiling((double)tokens.Count / batchSize);
            Console.WriteLine($"🚀 SendBulkNotificationV2Async: {tokens.Count} tokens, {totalBatches} batches");

            for (int i = 0; i < totalBatches; i++)
            {
                var currentBatch = tokens.Skip(i * batchSize).Take(batchSize).ToList();

                var tasks = currentBatch.Select(async token =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        var formBody = new Dictionary<string, string>
                        {
                    { "title", title ?? "FHS" },
                    { "body",  body  ?? ""   },
                    { "token", token         },
                    { "badge", badge.ToString() },
                    { "link",  link ?? ""    },
                    { "other", link ?? ""    },
                    { "tag",   Guid.NewGuid().ToString() },
                    { "sound", "default" }
                        };

                        var result = await FcmSendV2AsyncReturn(formBody);

                        if (!result.Success && !string.IsNullOrEmpty(result.Error))
                        {
                            // Token lỗi → disable để lần sau không gửi nữa
                            if (result.Error == "NotRegistered" ||
                                result.Error == "InvalidRegistration" ||
                                result.Error == "MismatchSenderId" ||
                                result.Error == "NotFound")
                            {
                                await DeactivateBadTokenAsync(result.Token, result.Error);
                            }
                            else
                            {
                                Console.WriteLine($"⚠️ Push fail {result.Error} for token {result.Token}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ FCM push failed: {ex.Message}");
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);

                if (i + 1 < totalBatches)
                {
                    // nghỉ 0.8–1.6s giữa batch để tránh throttle
                    await Task.Delay(rnd.Next(800, 1600));
                }
            }
        }

        // Gửi trực tiếp tới FCM Legacy (JSON) cho 1 token, dùng khi relay down (fallback)
        private async Task<FcmPushResult> SendDirectToFcmLegacyAsync(string token, string title, string body, string link, string badge)
        {
            if (string.IsNullOrWhiteSpace(token))
                return new FcmPushResult(null, false, "MissingToken");

            if (string.IsNullOrWhiteSpace(_apiKey) || string.IsNullOrWhiteSpace(_senderId))
                return new FcmPushResult(token, false, "MissingApiKeyOrSenderId");

            var payload = new
            {
                to = token,
                notification = new
                {
                    title = string.IsNullOrWhiteSpace(title) ? "FHS" : title,
                    body = body ?? "",
                    sound = "default",
                    badge = string.IsNullOrWhiteSpace(badge) ? "0" : badge
                },
                data = new
                {
                    link = link ?? "",
                    other = link ?? "",
                    tag = Guid.NewGuid().ToString()
                }
            };

            var json = JsonConvert.SerializeObject(payload);

            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://fcm.googleapis.com/fcm/send"))
            {
                req.Headers.TryAddWithoutValidation("Authorization", $"key={_apiKey}");
                req.Headers.TryAddWithoutValidation("Sender", $"id={_senderId}");
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using (var client = _httpClientFactory.CreateClient("FcmRelay"))
                using (var res = await client.SendAsync(req).ConfigureAwait(false))
                {
                    var resBody = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

                    if (res.IsSuccessStatusCode)
                    {
                        // Parse kiểu FCM legacy: { results: [ { message_id: "..."} ] } hoặc { results: [ { error: "NotRegistered"} ] }
                        try
                        {
                            dynamic obj = JsonConvert.DeserializeObject(resBody);
                            var results = obj != null ? obj.results : null;
                            if (results != null && results.Count > 0)
                            {
                                var r0 = results[0];
                                string err = r0 != null ? (string)r0.error : null;
                                if (!string.IsNullOrEmpty(err))
                                    return new FcmPushResult(token, false, err);
                            }
                        }
                        catch { /* không parse được → coi như OK nếu 2xx */ }

                        return new FcmPushResult(token, true, null);
                    }

                    // var mapped = MapFcmHttpError(resBody);
                    // return new FcmPushResult(token, false, mapped ?? res.StatusCode.ToString());
                    var mapped = MapFcmHttpError(resBody, (int)res.StatusCode);
                    return new FcmPushResult(token, false, mapped ?? res.StatusCode.ToString());
                }
            }
        }

        private static int _relayFailCount = 0;
        private static DateTime _relayOpenUntil = DateTime.MinValue;

        private static bool RelayOpen() => DateTime.UtcNow < _relayOpenUntil;
        private static void RelayReportFailure()
        {
            _relayFailCount++;
            if (_relayFailCount >= 3)
                _relayOpenUntil = DateTime.UtcNow.AddMinutes(1);
        }
        private static void RelayReportSuccess()
        {
            _relayFailCount = 0;
            _relayOpenUntil = DateTime.MinValue;
        }

        // ---- FCM HTTP v1: Lấy access token từ service account
        private async Task<string> GetFcmAccessTokenAsync()
        {
            var saPath = _config["FirebaseConfig:ServiceAccountJson"];
            if (string.IsNullOrWhiteSpace(saPath) || !File.Exists(saPath))
                throw new InvalidOperationException("ServiceAccountJson path is missing or not found.");

            GoogleCredential cred;
            using (var stream = File.OpenRead(saPath))
            {
                cred = GoogleCredential.FromStream(stream)
                       .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");
            }
            return await cred.UnderlyingCredential.GetAccessTokenForRequestAsync();
        }

        // ---- FCM HTTP v1: Gửi 1 token
        private async Task<bool> SendFcmV1Async(string token, string title, string body, string link, string badge)
        {
            var projectId = _config["FirebaseConfig:ProjectId"];
            if (string.IsNullOrWhiteSpace(projectId))
                throw new InvalidOperationException("FirebaseConfig:ProjectId is missing.");

            var url = $"https://fcm.googleapis.com/v1/projects/{projectId}/messages:send";
            var accessToken = await GetFcmAccessTokenAsync();

            var payload = new
            {
                message = new
                {
                    token = token,
                    notification = new
                    {
                        title = string.IsNullOrWhiteSpace(title) ? "FHS" : title,
                        body = body ?? ""
                    },
                    data = new
                    {
                        link = link ?? "",
                        other = link ?? "",
                        tag = Guid.NewGuid().ToString()
                    },
                    android = new
                    {
                        notification = new { sound = "default" }
                    },
                    apns = new
                    {
                        headers = new { apns_priority = "10" },
                        payload = new
                        {
                            aps = new
                            {
                                sound = "default",
                                badge = int.TryParse(badge, out var b) ? b : 0
                            }
                        }
                    }
                }
            };

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = _httpClientFactory.CreateClient(); // client mặc định
            using var res = await client.SendAsync(req).ConfigureAwait(false);
            var resBody = await res.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (res.IsSuccessStatusCode) return true;

            // Token chết: FCM v1 thường trả 404 + "Requested entity was not found"
            if ((int)res.StatusCode == 404 &&
                resBody.IndexOf("Requested entity was not found", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                await DeactivateBadTokenAsync(token, "NotRegistered");
            }
            else
            {
                Console.WriteLine($"❌ FCM v1 {res.StatusCode}: {resBody}");
            }
            return false;
        }

    }

    // Giữ đúng shape cũ để các nơi khác tạo HttpV1Body không lỗi
    public class HttpV1Body
    {
        public string id { get; set; }
        public string link { get; set; }
        public string image { get; set; }
        public string title { get; set; }
        public string body { get; set; }
        public string date { get; set; }
        public string username { get; set; }
        public string badge { get; set; }
    }


}
