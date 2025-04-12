using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Net;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using GsHoangAnh.Site;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.Net.Http;
//using Google.Apis.Auth.OAuth2;
using System.Web;
using Microsoft.Data.SqlClient;
using System.Data;

namespace GsHoangAnh.Api.Services
{
    public class SyncNotifyService
    {
        ApplicationDbContext db;
        FirebaseConfig config = new FirebaseConfig();

        string host;

        public SyncNotifyService(ApplicationDbContext db, IOptionsSnapshot<AppSettings> appSettings, IHttpContextAccessor httpcontextAcc)
        {
            this.db = db;
            this.config = appSettings.Value.FirebaseConfig;
            this.host = httpcontextAcc.HttpContext != null ? httpcontextAcc.HttpContext.Request.Host.Host : "unknow";
        }
        public async Task SyncFoodOrder()
        {
            try
            {
                // Lấy dữ liệu bằng LINQ
                var foodOrders = await (from fo in db.FoodOrders
                                        join u in db.Users on fo.UserName equals u.UserName
                                        where fo.OrderDate.Date == DateTime.Now.Date //&& fo.MealType == MealType.Dinner
                                        && (fo.Status == StatusOrder.Confirm || fo.Status == StatusOrder.Finish)
                                        group fo by new
                                        {
                                            fo.OrderDate,
                                            u.CardNo,
                                            fo.UserName,
                                            u.FullName,
                                            fo.SupplierCode
                                        } into g
                                        select new
                                        {
                                            LogTime = g.Key.OrderDate,
                                            CardNo = g.Key.CardNo,
                                            PsnNo = g.Key.UserName,
                                            PsnName = g.Key.FullName,
                                            Other = g.Sum(fo => fo.Total),
                                            CtrlNo = g.Key.SupplierCode == "NA" ? "42" : "30",
                                            CtrlName = g.Key.SupplierCode == "NA" ? "河城" : "明華"
                                        }).ToListAsync();
                // Kiểm tra nếu không có dữ liệu thì thoát luôn
                if (!foodOrders.Any())
                {
                    return;
                }

                // Đồng bộ dữ liệu vào bảng FoodSyncs
                var foodSyncs = foodOrders.Select(order => new FoodSync
                {
                    LogTime = order.LogTime,
                    CardNo = order.CardNo ?? "NO",
                    UserName = order.PsnNo,
                    PsnName = order.PsnName,
                    CtrlNo = order.CtrlNo,
                    CtrlName = order.CtrlName,
                    Other = order.Other % 1 == 0 ? ((int)order.Other).ToString() : order.Other.ToString("0.##"),
                    DateCreated = DateTime.Now,
                    Flag = "N", // Cập nhật giá trị Flag nếu cần
                    TransferTime = DateTime.Now // Sử dụng thời gian hiện tại hoặc giá trị khác hợp lý
                }).ToList();

                // Lấy danh sách các dòng FoodSyncs có LogTime trong 3 ngày gần nhất
                var fiveDaysAgo = DateTime.Now.AddDays(-3);

                // Lấy danh sách LogTime & CardNo để sử dụng trong truy vấn
                var existingFoodSyncs = await db.FoodSyncs
                    .Where(f => f.LogTime >= fiveDaysAgo)
                    .Select(f => new { f.CardNo, f.LogTime })
                    .ToListAsync();

                // Chuyển danh sách thành HashSet để tìm kiếm nhanh hơn
                var existingSyncSet = new HashSet<(string, DateTime)>(existingFoodSyncs.Select(f => (f.CardNo, f.LogTime)));

                var newFoodSyncs = foodSyncs
                    .Where(fs => !existingSyncSet.Contains((fs.CardNo, fs.LogTime)))
                    .ToList();

                // Nếu có bản ghi mới thì thêm vào bảng
                if (newFoodSyncs.Any())
                {
                    await db.FoodSyncs.AddRangeAsync(newFoodSyncs);
                    await db.SaveChangesAsync();
                }

            }
            catch (Exception ex)
            {
                string errorFilePath = "errors-food-sync.txt";
                string warningFilePath = "warnings-food-sync.txt";
                string errorMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error: {ex.Message}\n";
                string warningMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Warning: {ex.ToString()}\n";

                try
                {
                    // Tạo file lỗi nếu chưa tồn tại
                    if (!File.Exists(errorFilePath))
                    {
                        File.WriteAllText(errorFilePath, "");
                    }

                    // Đọc lỗi cũ nếu có
                    var existingErrors = File.ReadAllText(errorFilePath);

                    // Ghi lỗi mới lên đầu file
                    File.WriteAllText(errorFilePath, errorMessage + existingErrors);
                }
                catch (Exception fileEx)
                {
                    Console.WriteLine($"Failed to write error log: {fileEx.Message}");
                }

                try
                {
                    // Tạo file cảnh báo nếu chưa tồn tại
                    if (!File.Exists(warningFilePath))
                    {
                        File.WriteAllText(warningFilePath, "");
                    }

                    // Đọc cảnh báo cũ nếu có
                    var existingWarnings = File.ReadAllText(warningFilePath);

                    // Ghi cảnh báo mới lên đầu file
                    File.WriteAllText(warningFilePath, warningMessage + existingWarnings);
                }
                catch (Exception fileEx)
                {
                    Console.WriteLine($"Failed to write warning log: {fileEx.Message}");
                }
            }
        }


    }
}