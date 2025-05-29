using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.Globalization;
using ClosedXML.Excel;
using System.IO;
using System.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class FoodSyncsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150,
        string search = "", DateTime? logTime = null, string flag = "", bool cardNoNull = false, string ctrlNo = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.FoodSyncs.Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.CardNo.Contains(search) || t.PsnName.Contains(search)
                || t.CtrlNo.Contains(search)
                || t.CtrlName.Contains(search))).AsNoTracking();
                if (!string.IsNullOrWhiteSpace(ctrlNo))
                {
                    query = query.Where(t => t.CtrlNo == ctrlNo);
                }

                if (!string.IsNullOrWhiteSpace(flag))
                {
                    query = query.Where(t => t.Flag == flag);
                }

                if (logTime.HasValue)
                {
                    //var nowDate = DateTime.Now;
                    query = query.Where(t => logTime.Value.Date.CompareTo(t.LogTime.Date) == 0);
                }
                if (cardNoNull)
                {
                    query = query.Where(t => t.CardNo == null);
                }
                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.LogTime);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodSync(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search);
                }
                return Ok(
                    new
                    {
                        total = total,
                        items = list,
                    }
                );
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    ex = ex
                });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] FoodSync model)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                if (string.IsNullOrWhiteSpace(model.CardNo))
                {
                    return Error(new
                    {
                        error = true,
                        field = "CardNo",
                        message = "Cần nhập mã CardNo"
                    });
                }

                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "Chưa có thông tin VNW"
                    });
                }
                //var found = await db.FoodSyncs.FirstOrDefaultAsync(t => model.LogTime.Date.CompareTo(t.LogTime.Date) == 0 && t.UserName == model.UserName);
                var logTime = model.LogTime;
                var start = logTime.AddSeconds(-logTime.Second).AddMilliseconds(-logTime.Millisecond);
                var end = start.AddMinutes(1);
                var found = await db.FoodSyncs
                    .FirstOrDefaultAsync(t =>
                        t.UserName == model.UserName && t.CardNo == "NO" &&
                        t.LogTime >= start && t.LogTime < end);


                if (found != null)
                {
                    // Xoá bản ghi cũ
                    db.FoodSyncs.Remove(found);
                    await db.SaveChangesAsync(); // Phải SaveChanges trước khi thêm bản mới

                    // Tạo bản ghi mới với CardNo mới
                    var newEntity = new FoodSync
                    {
                        CardNo = model.CardNo,
                        UserName = found.UserName,
                        LogTime = found.LogTime,
                        //
                        PsnName = found.PsnName,
                        CtrlNo = found.CtrlNo,
                        CtrlName = found.CtrlName,
                        Other = found.Other,
                        DateCreated = DateTime.Now,
                        Flag = "N", // Cập nhật giá trị Flag nếu cần
                        TransferTime = DateTime.Now
                    };

                    db.FoodSyncs.Add(newEntity);

                    // Cập nhật CardNo trong bảng User
                    var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                    if (user != null)
                    {
                        user.CardNo = model.CardNo;
                    }

                    await db.SaveChangesAsync();
                    return Success();
                }
                else
                {
                    return Error(new
                    {
                        Message = "Not found!",
                        model = model
                    });
                }

            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpDelete]
        public async Task<IActionResult> Delete(DateTime logTime, string cardNo)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                var user = CurrentUser; //null or UserName
                var found = await db.FoodSyncs.FirstOrDefaultAsync(t => logTime.Date.CompareTo(t.LogTime.Date) == 0 && t.CardNo == cardNo);
                if (found != null)
                {
                    if (!admin)
                    {
                        return Error("Bạn không có quyền để xóa");
                    }
                    db.FoodSyncs.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpPost("syncByDate")]
        public async Task<IActionResult> SyncDataByDate(DateTime logTime)
        {
            try
            {
                var user = CurrentUser; //null or UserName
                // Lấy dữ liệu bằng LINQ
                var foodOrders = await (from fo in db.FoodOrders
                                        join u in db.Users on fo.UserName equals u.UserName
                                        where fo.OrderDate.Date == logTime.Date //&& fo.MealType == MealType.Dinner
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
                    return Error(new
                    {
                        Message = "Not data"
                    });
                }
                int countSuccess = 0;
                int countError = 0;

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
                    countSuccess = newFoodSyncs.Count();
                    await db.FoodSyncs.AddRangeAsync(newFoodSyncs);
                    await db.SaveChangesAsync();
                }
                countError = foodOrders.Count() - countSuccess;
                return Ok(new
                {
                    countAll = countSuccess + countError,
                    countSuccess = countSuccess,
                    countError = countError
                });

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
                    if (!System.IO.File.Exists(errorFilePath))
                    {
                        System.IO.File.WriteAllText(errorFilePath, "");
                    }

                    // Đọc lỗi cũ nếu có
                    var existingErrors = System.IO.File.ReadAllText(errorFilePath);

                    // Ghi lỗi mới lên đầu file
                    System.IO.File.WriteAllText(errorFilePath, errorMessage + existingErrors);
                }
                catch (Exception fileEx)
                {
                    Console.WriteLine($"Failed to write error log: {fileEx.Message}");
                }

                try
                {
                    // Tạo file cảnh báo nếu chưa tồn tại
                    if (!System.IO.File.Exists(warningFilePath))
                    {
                        System.IO.File.WriteAllText(warningFilePath, "");
                    }

                    // Đọc cảnh báo cũ nếu có
                    var existingWarnings = System.IO.File.ReadAllText(warningFilePath);

                    // Ghi cảnh báo mới lên đầu file
                    System.IO.File.WriteAllText(warningFilePath, warningMessage + existingWarnings);
                }
                catch (Exception fileEx)
                {
                    Console.WriteLine($"Failed to write warning log: {fileEx.Message}");
                }
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        public async Task SyncFoodOrder(DateTime logTime)
        {

        }



    }
}