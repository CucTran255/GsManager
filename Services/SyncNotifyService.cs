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

namespace GsHoangAnh.Api.Services
{
    public class SyncNotifyService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<SyncNotifyService> _logger;

        public SyncNotifyService(ApplicationDbContext db, ILogger<SyncNotifyService> logger)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            var warnFile  = Path.Combine(logDir, "warnings-food-sync.txt");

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
    }
}
