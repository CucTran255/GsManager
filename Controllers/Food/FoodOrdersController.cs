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
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using PdfSharpCore.Fonts;


namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class FoodOrdersController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "",
        string username = "", bool sort = true, DateTime? orderDate = null,
        MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null,
        string place = "", string supplierCode = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);

                var query = db.FoodOrders.Include(t => t.Logs).Include(t => t.Place)//.Include(t=>t.SupplierCode)
                .Include(t => t.Details)
                .ThenInclude(t => t.Food)
                .Where(t => (string.IsNullOrWhiteSpace(username) || t.UserName == username)
                &&
                (string.IsNullOrWhiteSpace(place) || t.PlaceCode == place) &&
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search))).AsNoTracking();
                if (string.IsNullOrWhiteSpace(username))
                {
                    query = query.Where(t => (((string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") && (string.IsNullOrWhiteSpace(t.SupplierCode) || t.SupplierCode == "EE"))
                                    || t.SupplierCode == supplierCode));
                }
                if (orderDate.HasValue)
                {
                    //var nowDate = DateTime.Now;
                    query = query.Where(t => orderDate.Value.Date.CompareTo(t.OrderDate.Date) == 0);
                }

                if (mealType.HasValue)
                {
                    query = query.Where(t => t.MealType == mealType.Value);
                }
                if (actionType.HasValue)
                {
                    query = query.Where(t => t.ActionType == actionType.Value);
                }
                if (status.HasValue)
                {
                    query = query.Where(t => t.Status == status.Value);
                }

                //#Total
                var total = await query.CountAsync();
                var money = await query.SumAsync(t => t.Total);
                var totalPending = await query.CountAsync(t => t.Status == StatusOrder.Pending);
                var totalConfirm = await query.CountAsync(t => t.Status == StatusOrder.Confirm);
                var totalFinish = await query.CountAsync(t => t.Status == StatusOrder.Finish);
                if (sort)
                    query = query.OrderByDescending(t => t.OrderDate);
                else query = query.OrderBy(t => t.OrderDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodOrder(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, username, sort, orderDate, mealType, actionType, status, place, supplierCode);
                }
                //20241107-tính toán tiền cho người dùng biết
                // Ngày hiện tại
                DateTime currentDate = DateTime.Now;
                // Tính ngày 20 của tháng trước
                DateTime toDate = new DateTime(currentDate.Year, currentDate.Month, 1).AddMonths(-1).AddDays(19);
                // Tính ngày 21 của tháng trước so với toDate
                DateTime fromDate = toDate.AddMonths(-1).AddDays(1);
                var query2 = db.FoodOrders.Where(t => t.UserName == CurrentUserName
                && (fromDate.Date <= t.OrderDate.Date && t.OrderDate.Date <= toDate.Date)).AsNoTracking();
                var totalQuery = await query2.CountAsync();
                var moneyQuery = await query2.SumAsync(t => t.Total);

                //
                DateTime fromDateCurrent = toDate.AddDays(1);
                var query3 = db.FoodOrders.Where(t => t.UserName == CurrentUserName
                && (fromDateCurrent.Date <= t.OrderDate.Date && t.OrderDate.Date <= currentDate.Date)).AsNoTracking();
                var totalQueryCurrent = await query3.CountAsync();
                var moneyQueryCurrent = await query3.SumAsync(t => t.Total);

                return Ok(
                    new
                    {
                        page = page,
                        pageSize = pageSize,
                        //thống kê tháng trước
                        fromDate = fromDate,
                        toDate = toDate,
                        totalQuery = totalQuery,
                        moneyQuery = moneyQuery,
                        //thống kê tháng này
                        fromDateCurrent = fromDateCurrent,
                        toDateCurrent = currentDate,
                        totalQueryCurrent = totalQueryCurrent,
                        moneyQueryCurrent = moneyQueryCurrent,
                        //
                        totalPending = totalPending,
                        totalConfirm = totalConfirm,
                        totalFinish = totalFinish,
                        money = money,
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

        /// <summary>
        /// Lấy toàn bộ danh sách (Dành cho điện thoại)
        /// </summary>
        /// <returns></returns>
        [HttpGet("getListMobile")]
        public async Task<IActionResult> GetListMobile(int page = 1, int pageSize = 60, string search = "",
        string username = "", bool sort = true, DateTime? orderDate = null,
        int? mealType = null, ActionType? actionType = null, StatusOrder? status = null,
        string place = "", string supplierCode = "")
        {
            try
            {
                var query = FormatFoodOrderListMobile(page - 1, pageSize, orderDate.HasValue ? orderDate.Value.ToString("yyyy-MM-dd") : "",
                               mealType, search, supplierCode).ToList();

                var list = db.FoodOrders.Where(t => (t.SupplierCode == supplierCode)).AsNoTracking();

                return Ok(new
                {
                    page = page,
                    pageSize = pageSize,
                    total = list.Count(),
                    totalList = query.Count(),
                    items = query
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }


        [HttpGet("{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var query = db.FoodOrders.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatFoodOrder(query).ToListAsync()).FirstOrDefault());
                }
                return Error("Not found");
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

        [HttpGet("histories/{username}")]
        public async Task<IActionResult> MyHistory(string username)
        {
            try
            {
                var query = db.FoodOrders.Where(t => t.UserName == username.ToUpper()).AsNoTracking();
                if (query.Any())
                {
                    query = query.OrderByDescending(t => t.OrderDate);
                    var total = await query.CountAsync();
                    return Ok(new
                    {
                        total = total,
                        items = await FormatFoodOrder(query).ToListAsync()
                    });
                }
                return Error("Not found");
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

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] FoodOrderBody model)
        {
            try
            {
                if (model.FoodDayType == FoodDayType.GuestHouse || model.FoodDayType == FoodDayType.HolidayReservation)
                {
                    model.PlaceCode = "EE";
                }
                if (model.FoodDayType == FoodDayType.Other)
                {
                    model.PlaceCode = "EE";//9F
                }
                if (string.IsNullOrWhiteSpace(model.PlaceCode))
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Địa điểm chưa được nhập"
                    });
                }

                var place = await db.Places.FirstOrDefaultAsync(t => t.Code == model.PlaceCode);
                if (place == null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Địa điểm bạn chọn không tồn tại trong hệ thống"
                    });
                }

                var foodOrder = model.Details
                    .GroupBy(t => t.MealType)
                    .Select(item => new FoodOrderGroupByBody
                    {
                        MealType = item.Key,
                        Details = item.ToList()
                    })
                    .ToList();

                var foodOrders = new List<FoodOrder>();
                int i = 0;

                foreach (var item in foodOrder)
                {
                    string diningTime = "";
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(model.DiningTimes))
                        {
                            var dinningTemps = model.DiningTimes.Split(';');
                            if (dinningTemps.Count() > 2)
                            {
                                diningTime = dinningTemps[(item.MealType == MealType.Breakfast ? 0 : item.MealType == MealType.Lunch ? 1 : 2)];
                            }
                        }
                    }
                    catch { }
                    if (string.IsNullOrWhiteSpace(diningTime))
                    {
                        diningTime = item.MealType == MealType.Breakfast ? "07:00" : item.MealType == MealType.Lunch ? "11:30" : "17:30";
                    }

                    i++;
                    string code = (item.MealType == MealType.Breakfast ? "SG" : item.MealType == MealType.Lunch ? "TR" : "TO") + (DateTime.Now.ToString("-yyMMddHHmmss") + i.ToString());

                    // Detail
                    var details = new List<FoodOrderDetail>();
                    foreach (var detail in item.Details)
                    {
                        details.Add(new FoodOrderDetail
                        {
                            FoodId = detail.FoodId,
                            OrderCode = code,
                            Quantity = detail.Quantity,
                            Unit = detail.Unit,
                            Price = detail.Price
                        });
                    }

                    // Calculate total bill
                    var total = item.Details.Sum(t => (t.Price * t.Quantity));

                    DateTime orderDate = new DateTime(model.OrderDate.Year, model.OrderDate.Month, model.OrderDate.Day, DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second);

                    //20241125 gán nhà cung cấp theo NCC của Món ăn.
                    try
                    {
                        if (model.SupplierCode != "9F")
                        {
                            var food = await db.Foods.FirstOrDefaultAsync(t => details.FirstOrDefault().FoodId == t.Id);
                            if (!string.IsNullOrWhiteSpace(food.SupplierCode))
                                model.SupplierCode = food.SupplierCode;
                        }
                    }
                    catch { }

                    var foodOrderEntry = new FoodOrder
                    {
                        Code = code,
                        UserName = CurrentUserName,
                        PlaceCode = model.PlaceCode,
                        ActionType = model.ActionType,
                        OrderDate = orderDate,
                        CreateDate = DateTime.Now,
                        MealType = item.MealType,
                        Total = total,
                        Status = StatusOrder.Pending,
                        FullName = CurrentUser.FullName,
                        DepartCode = CurrentUser.DepartmentCode,
                        Details = details,
                        DiningTime = diningTime,
                        //20241026
                        SupplierCode = (string.IsNullOrWhiteSpace(model.SupplierCode)) ? "EE" : model.SupplierCode,
                        //20241219
                        TableCode = model.TableCode
                    };

                    foodOrders.Add(foodOrderEntry);
                }

                if (foodOrders.Any())
                {
                    //Kiểm tra số lượng tồn kho trước khi lưu
                    try
                    {
                        foreach (var checkOrder in foodOrders)
                        {
                            var foodDays = db.FoodDays.Include(i => i.Food).Where(t => t.FoodDate.Date == checkOrder.OrderDate.Date
                            && t.MealType == checkOrder.MealType).AsNoTracking();
                            foreach (var checkDetail in checkOrder.Details)
                            {
                                var foundFood = foodDays.FirstOrDefault(t => t.FoodId == checkDetail.FoodId);
                                if (foundFood != null)
                                {
                                    if ((foundFood.Quantity - foundFood.QuantityOrder) < checkDetail.Quantity)
                                    {
                                        return Error(string.Format("Món {0}{1} số lượng tồn kho hiện tại là {2}", foundFood.Food.NameTw, foundFood.Food.NameTw, foundFood.Quantity - foundFood.QuantityOrder));
                                    }
                                    else
                                    {
                                        //foundFood.QuantityOrder = foundFood.QuantityOrder + checkDetail.Quantity;
                                        foundFood.QuantityOrder += checkDetail.Quantity;
                                        db.FoodDays.Update(foundFood);
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                    //save
                    await db.FoodOrders.AddRangeAsync(foodOrders);
                    await db.SaveChangesAsync();
                    //save customer
                    try
                    {
                        var customer = db.Customers.Where(t => t.UserName == CurrentUserName).FirstOrDefault();
                        if (customer == null)
                        {
                            db.Customers.Add(new Customer
                            {
                                UserName = CurrentUserName,
                                PlaceCode = CurrentUser.DepartmentCode,
                                //PhoneCompany = CurrentUser.PhoneCompany,
                                PhoneMobile = CurrentUser.PhoneNumber,
                                //
                                JoinDate = DateTime.Now,
                                ActiveDate = DateTime.Now,
                                Status = Status.Active
                            });
                            await db.SaveChangesAsync();
                        }
                    }
                    catch { }
                    return Success();
                }

                return Error(new
                {
                    Message = "Lỗi máy chủ, Không thể lưu!"
                });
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


        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] FoodOrder model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if(!(admin || adminDepart || found.UserName!=CurrentUserName)){
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                var found = db.FoodOrders.FirstOrDefault(t => t.Code == code);
                if (!(admin || adminDepart || found.UserName != CurrentUserName))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                if (found != null)
                {
                    if (found.UserName != model.UserName)
                    {
                        found.UserName = model.UserName;
                    }
                    var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                    found.FullName = user != null ? user.FullName : "No Name";
                    found.DepartCode = user != null ? user.DepartmentCode : "No Depart code";
                    //found.Code = model.Code;

                    found.PlaceCode = model.PlaceCode;
                    found.ActionType = model.ActionType;
                    found.OrderDate = model.OrderDate;
                    found.CreateDate = model.CreateDate;
                    found.MealType = model.MealType;
                    found.Total = model.Total;
                    found.Status = model.Status;
                    if (!string.IsNullOrWhiteSpace(model.DiningTime))
                        found.DiningTime = model.DiningTime;
                    await db.SaveChangesAsync();
                    await UpdateStatus(found, 0, LogType.Update);
                    return Success();
                }
                else
                {
                    return Error("Not found!");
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

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 2 || t.RoleId == 5);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if(!(admin || adminDepart || found.UserName!=CurrentUserName)){
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                var found = db.FoodOrders.Include(t => t.Details).Include(t => t.Logs).Where(t => t.Code == code).FirstOrDefault();

                if (found != null && (found.Status == StatusOrder.Pending || admin))
                {
                    if (!(admin || adminDepart || found.UserName == CurrentUserName))
                    {
                        return Error("Bạn không có quyền xóa");
                    }
                    if ((found.Status == StatusOrder.Finish || found.Status == StatusOrder.Confirm) && (!admin))
                    {
                        return Error("Đơn này đã xác nhận/hoàn tất, không thể xóa");
                    }

                    //reset số lượng tồn kho trở lại ban đầu sau khi xóa
                    try
                    {
                        var foodDays = db.FoodDays.Include(i => i.Food).Where(t => t.FoodDate.Date == found.OrderDate.Date
                            && t.MealType == found.MealType).AsNoTracking();
                        foreach (var checkDetail in found.Details)
                        {
                            var foundFood = foodDays.FirstOrDefault(t => t.FoodId == checkDetail.FoodId);
                            if (foundFood != null)
                            {
                                foundFood.QuantityOrder -= checkDetail.Quantity;
                                db.FoodDays.Update(foundFood);
                            }
                        }
                    }
                    catch { }

                    string userName = found.UserName;
                    //
                    if (found.Logs != null && found.Logs.Any())
                        db.FoodLogs.RemoveRange(found.Logs);
                    if (found.Details != null && found.Details.Any())
                    {
                        db.FoodOrderDetails.RemoveRange(found.Details);
                    }
                    db.FoodOrders.Remove(found);
                    await db.SaveChangesAsync();
                    //await UpdateStatus(tempNew, 0, LogType.Delete);
                    await AddLogAsync(0, LogObject.FoodOrder, LogType.Delete, string.Format("Đã được xóa bởi {0}: Mã đơn {1} - {2}", CurrentUserName, code, userName));
                    return Success();
                }
                return Error("Đơn này đã được xác nhận hoặc bạn không có quyền xóa");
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

        [HttpPost("status")]
        public async Task<IActionResult> UpdateStatus(string code, StatusOrder status)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if(!(admin || adminDepart || found.UserName!=CurrentUserName)){
                //     return Error("Bạn không có quyền thực hiện!");
                // }
                if (status <= 0)
                {
                    return Error("Không phát hiện được trạng thái mà bạn chọn");
                }

                var found = db.FoodOrders.FirstOrDefault(t => t.Code == code);
                if (found.Status == StatusOrder.Finish)
                {
                    return Error("Đơn này đã hoàn tất, không thể thay đổi");
                }
                if (found != null)
                {
                    if (!(admin || adminDepart || found.UserName == CurrentUserName))
                    {
                        return Error("Bạn không có quyền thực hiện chức năng này!");
                    }

                    found.Status = status;
                    await UpdateStatus(found, status, LogType.UpdateStatus);
                    await db.SaveChangesAsync();
                    try
                    {
                        if (status == StatusOrder.Confirm)
                        {
                            var notifyUsers = db.Users.Where(t => found.UserName == t.UserName);
                            if (notifyUsers.Any())
                            {
                                await SendNotificationAsync("FHS訂餐-đặt món",
                                        string.Format("Thực đơn bạn đặt đã được duyệt (您的菜正在準備中)"),
                                        string.Format("food/{0}", found.Code),
                                        notifyUsers.Select(t => t.Id).Distinct().ToArray());
                            }
                        }
                    }
                    catch { }

                    var query = db.FoodOrders.Where(t => t.Code == code).AsNoTracking();
                    if (query.Any())
                    {
                        return Ok((await FormatFoodOrder(query).ToListAsync()).FirstOrDefault());
                    }
                }

                return Error("Not found");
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

        [HttpPost("changeTable")]
        public async Task<IActionResult> ChangeTable(string code, string table)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if(!(admin || adminDepart || found.UserName!=CurrentUserName)){
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                var found = db.FoodOrders.FirstOrDefault(t => t.Code == code);
                if (!(admin || adminDepart || found.UserName != CurrentUserName))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                if (found != null)
                {
                    
                    found.TableCode = string.IsNullOrWhiteSpace(table) ? null : table;
                    await db.SaveChangesAsync();
                    await UpdateStatus(found, 0, LogType.Update);
                    return Success();
                }
                else
                {
                    return Error("Not found!");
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

        [HttpPost("statusList")]
        public async Task<IActionResult> UpdateStatusList([FromBody] FoodUpdateStatusRequest request)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                var foodOrders = await db.FoodOrders.Where(t => t.Status != StatusOrder.Finish && request.Codes.Contains(t.Code)).ToListAsync();
                if (foodOrders.Any())
                {
                    try
                    {
                        foreach (var order in foodOrders)
                        {
                            var oldStatus = order.Status;
                            order.Status = request.Status;
                            // Lưu lịch sử log
                            await UpdateStatus(order, request.Status, LogType.UpdateStatus);
                        }

                        // Lưu các thay đổi vào cơ sở dữ liệu
                        await db.SaveChangesAsync();
                        try
                        {
                            if (foodOrders == null)
                            {
                                throw new ArgumentNullException(nameof(foodOrders));
                            }
                            if (request.Status == StatusOrder.Confirm)
                            {
                                var notifyUsers = db.Users.Where(t => foodOrders.Select(t => t.UserName).Contains(t.UserName));
                                if (notifyUsers.Any())
                                {
                                    await SendNotificationAsync("FHS訂餐-đặt món",
                                            string.Format("Thực đơn bạn đặt đã được duyệt (您的菜正在準備中)"),
                                            "food/list",
                                            notifyUsers.Select(t => t.Id).Distinct().ToArray());
                                }
                            }
                        }
                        catch { }

                        return Ok(new
                        {
                            message = "Cập nhật Thành công",
                            totalCode = request.Codes.Count(),
                            totalSync = foodOrders.Count()
                        });
                    }
                    catch (Exception e)
                    {
                        return Error(new
                        {
                            message = "Xảy ra lỗi trong quá trình đồng bộ.",
                            detail = e
                        });
                    }

                    // found.Status = status;
                    // await UpdateStatus(found, status, LogType.UpdateStatus);
                    // await db.SaveChangesAsync();

                    // var query = db.FoodOrders.Where(t => t.Code == code).AsNoTracking();
                    // if (query.Any())
                    // {
                    //     return Ok((await FormatFoodOrder(query).ToListAsync()).FirstOrDefault());
                    // }
                }

                return Error("Not found");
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

        public async Task<IActionResult> UpdateStatus(FoodOrder found, StatusOrder status, LogType logType)
        {
            string content = "";
            switch (status)
            {
                case StatusOrder.Pending:
                    content = "Chờ xác nhận";
                    break;
                case StatusOrder.Confirm:
                    content = "Đã xác nhận";
                    break;

                case StatusOrder.Working:
                    content = "Đang chuẩn bị món";
                    break;

                case StatusOrder.Delivering:
                    content = "Đang giao hàng";
                    break;
                case StatusOrder.Ready:
                    content = "Đã có món ăn";
                    break;
                case StatusOrder.Finish:
                    content = "Hoàn tất (đã dùng món)";
                    break;
                default:
                    switch (logType)
                    {
                        case LogType.Delete:
                            content = "Xóa đơn đặt món";
                            break;
                        case LogType.Create:
                            content = "Đã tạo đơn đặt món";
                            break;
                        case LogType.Update:
                            content = "Sửa đổi thông tin đặt món";
                            break;
                    }
                    break;

            }
            await FoodAddLogAsync(found.Code, CurrentUserName, found.UserName, content, logType);
            return null;
        }



        public IQueryable<FoodOrder> GetDataExcel(int page = 1, int pageSize = 550,
                                        string search = null, string code = null,
                                         string creator = null, DateTime? from = null, DateTime? to = null,
                                         MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null, string supplierCode = "")
        {
            try
            {
                if (!from.HasValue)
                {
                    from = (DateTime.Now).AddDays(-1);
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }
                var query = db.FoodOrders.Include(c => c.FoodSupplier)
                .Include(c => c.Place).Include(c => c.Details).ThenInclude(t => t.Food)
                .Where(t =>
                (((string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") && (string.IsNullOrWhiteSpace(t.SupplierCode) || t.SupplierCode == "EE"))
                || t.SupplierCode == supplierCode) &&
                (status == null || t.Status == status.Value) &&
                (from.Value.Date <= t.OrderDate.Date && t.OrderDate.Date <= to.Value.Date)).AsNoTracking();
                if (mealType.HasValue)
                {
                    query = query.Where(t => t.MealType == mealType.Value);
                }
                if (actionType.HasValue)
                {
                    query = query.Where(t => t.ActionType == actionType.Value);
                }
                return query;
            }
            catch
            {
                return null;
            }
        }

        [HttpGet("excel")]
        public async Task<IActionResult> ExportExcel(DateTime? myDate = null,
       MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null,
       string ctrlNo = "30", string ctrlName = "明華", string supplierCode = "")
        {
            try
            {
                if (!myDate.HasValue)
                {
                    myDate = DateTime.Now;
                }

                var query = FormatFoodOrderUser(myDate.Value.ToString("yyyy-MM-dd"),
                    (mealType == MealType.Breakfast ? 1 : mealType == MealType.Lunch ? 2 : 3),
                    supplierCode).ToList();

                if (query.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        myDate = myDate,
                        mealType = mealType
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Order.xlsx";

                using (var workbook = new XLWorkbook())
                {
                    IXLWorksheet worksheet = workbook.Worksheets.Add("Report FHS");

                    // Định dạng cột và tiêu đề
                    worksheet.Column(1).Width = 22;
                    worksheet.Column(2).Width = 20;
                    worksheet.Column(3).Width = 18;
                    worksheet.Column(4).Width = 23;
                    worksheet.Column(5).Width = 10;
                    worksheet.Column(6).Width = 10;
                    worksheet.Column(7).Width = 10;

                    worksheet.Cell("A1").Value = "LogTime";
                    worksheet.Cell("B1").Value = "CardNo";
                    worksheet.Cell("C1").Value = "PsnNo";
                    worksheet.Cell("D1").Value = "PsnName";
                    worksheet.Cell("E1").Value = "CtrlNo";
                    worksheet.Cell("F1").Value = "CtrlName";
                    worksheet.Cell("G1").Value = "Money";

                    worksheet.Range("A1:G1").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    worksheet.Range("A1:G1").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                    var startRow = 1;
                    var endRow = 1;
                    string cardNo = "3200";

                    for (int index = 1; index <= query.Count; index++)
                    {
                        endRow = index + startRow;
                        var userName = query[index - 1].UserName;
                        var cardNoFull = string.IsNullOrWhiteSpace(query[index - 1].CardNo)
                            ? string.Format("{0}{1}0", cardNo, userName.Remove(0, 3))
                            : query[index - 1].CardNo;

                        // Lưu thời gian dưới dạng chuỗi
                        var dateTimeValue = DateTime.ParseExact(
                            $"{query[index - 1].OrderDate:yyyy/MM/dd} {query[index - 1].DiningTime}:00",
                            "yyyy/MM/dd HH:mm:ss",
                            null
                        );

                        // Cột LogTime - Lưu chuỗi thời gian nguyên vẹn
                        worksheet.Cell(endRow, 1).SetValue<string>(dateTimeValue.ToString("yyyy/MM/dd HH:mm:ss"));

                        // Định dạng cột LogTime thành văn bản để tránh định dạng tự động của Excel
                        worksheet.Column(1).Style.NumberFormat.SetFormat("@");

                        // Cột CardNo - Lưu chuỗi số nguyên vẹn
                        worksheet.Cell(endRow, 2).SetValue<string>(cardNoFull);
                        worksheet.Column(2).Style.NumberFormat.SetFormat("@");

                        worksheet.Cell(endRow, 3).Value = query[index - 1].UserName;
                        worksheet.Cell(endRow, 4).Value = query[index - 1].FullName;
                        worksheet.Cell(endRow, 5).Value = ctrlNo;
                        worksheet.Cell(endRow, 6).Value = ctrlName;
                        worksheet.Cell(endRow, 7).Value = query[index - 1].Total;
                    }

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(content, contentType, fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }


        [HttpGet("pdf")]
        public async Task<IActionResult> ExportPdf(string code)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                var found = await db.FoodOrders.Include(c => c.Details).ThenInclude(t => t.Food).FirstOrDefaultAsync(t => t.Code == code);
                if (found == null)
                {
                    return Error("Not found");
                }

                // Tạo một tài liệu PDF mới
                using (PdfDocument document = new PdfDocument())
                {

                    // Tạo một trang mới
                    PdfPage pdfPage = document.AddPage();
                    XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

                    /// Đặt font 
                    var options = new XPdfFontOptions(PdfFontEmbedding.Always);
                    XFont fontTitle = new XFont("DFKai-SB", 14, XFontStyle.Bold);
                    XFont fontContent = new XFont("DFKai-SB", 12, XFontStyle.Regular);
                    XFont fontTitleVN = new XFont("Times New Roman", 14, XFontStyle.Bold);
                    XFont fontContentVN = new XFont("Times New Roman", 12, XFontStyle.Regular);


                    // Vẽ tiêu đề
                    gfx.DrawString("HÓA ĐƠN/", fontTitleVN, XBrushes.Black, new XRect(0, 20, pdfPage.Width, 40), XStringFormats.Center);
                    gfx.DrawString("訂單收據", fontTitle, XBrushes.Black, new XRect(70, 20, pdfPage.Width, 40), XStringFormats.Center);

                    // Vẽ thông tin hóa đơn
                    gfx.DrawString($"代碼: {found.Code}", fontContent, XBrushes.Black,
                        new XRect(40, 70, pdfPage.Width, 20), XStringFormats.TopLeft);
                    gfx.DrawString($"- 日期：{found.OrderDate.ToString("yyyy-MM-dd HH:mm")}", fontContent, XBrushes.Black,
                    new XRect(200, 70, pdfPage.Width, 20), XStringFormats.TopLeft);

                    gfx.DrawString($"人員代號：{found.UserName}", fontContent, XBrushes.Black,
                        new XRect(40, 90, pdfPage.Width, 20), XStringFormats.TopLeft);
                    gfx.DrawString($"- 姓名：{found.FullName} - 部門：{found.DepartCode}", fontContent, XBrushes.Black,
                        new XRect(200, 90, pdfPage.Width, 20), XStringFormats.TopLeft);

                    // gfx.DrawString($"日期：{found.OrderDate.ToString("yyyy-MM-dd HH:mm")}", fontContent, XBrushes.Black,
                    //     new XRect(40, 110, pdfPage.Width, 20),
                    //     XStringFormats.TopLeft);

                    // Thêm dòng kẻ dưới thông tin hóa đơn
                    gfx.DrawLine(XPens.Black, 40, 110, pdfPage.Width - 40, 110);

                    // Thêm thông tin về các mục trong hóa đơn
                    int yPosition = 130;
                    gfx.DrawString("STT", fontContent, XBrushes.Black, new XRect(40, yPosition, 50, 20), XStringFormats.TopLeft);
                    gfx.DrawString("說明", fontContent, XBrushes.Black, new XRect(100, yPosition, 200, 20), XStringFormats.TopLeft);
                    gfx.DrawString("數量", fontContent, XBrushes.Black, new XRect(300, yPosition, 100, 20), XStringFormats.TopLeft);
                    gfx.DrawString("單價", fontContent, XBrushes.Black, new XRect(400, yPosition, 100, 20), XStringFormats.TopLeft);
                    gfx.DrawString("金額", fontContent, XBrushes.Black, new XRect(500, yPosition, 100, 20), XStringFormats.TopLeft);
                    yPosition += 20;

                    // Dữ liệu mẫu
                    string[][] items = new string[][]
                    {
                        new string[] { "1", "Cơm ngon", "2", "50,000", "100,000" },
                        new string[] { "2", "Canh chua", "1", "20,000", "20,000" }
                    };
                    int i = 0;
                    if (found.Details.Any())
                        found.Details.ToList().ForEach(item =>
                        {
                            i++;
                            gfx.DrawString($"{i}", fontContent, XBrushes.Black, new XRect(40, yPosition, 50, 20), XStringFormats.TopLeft);
                            gfx.DrawString($"{item.Food.NameVi}", fontContentVN, XBrushes.Black, new XRect(100, yPosition, 200, 20), XStringFormats.TopLeft);
                            gfx.DrawString($"{item.Food.NameTw}", fontContent, XBrushes.Black, new XRect(100, yPosition + 18, 200, 20), XStringFormats.TopLeft);
                            gfx.DrawString($"{item.Quantity} {item.Unit}", fontContent, XBrushes.Black, new XRect(300, yPosition, 100, 20), XStringFormats.TopLeft);
                            gfx.DrawString($"{item.Price}", fontContent, XBrushes.Black, new XRect(400, yPosition, 100, 20), XStringFormats.TopLeft);
                            gfx.DrawString($"{(item.Price * item.Quantity)}", fontContent, XBrushes.Black, new XRect(500, yPosition, 100, 20), XStringFormats.TopLeft);
                            yPosition += 40;
                        });

                    // Tổng tiền
                    gfx.DrawString($"Tổng tiền: {found.Total} đ", fontContentVN, XBrushes.Black, new XRect(40, yPosition, pdfPage.Width, 20), XStringFormats.TopLeft);

                    // Lưu tài liệu PDF vào memory stream
                    MemoryStream stream = new MemoryStream();
                    document.Save(stream, false);
                    stream.Position = 0;

                    // Trả về tệp PDF dưới dạng phản hồi HTTP
                    return File(stream.ToArray(), "application/pdf", $"order-{DateTime.Now.ToString("yyyy-MM-dd-HHmm")}-{found.FullName}.pdf");
                }
                //return Success();
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        // Hàm tạo bản sao của FoodOrder
        private FoodOrder CloneFoodOrder(FoodOrder model)
        {
            // Tạo bản sao của FoodOrder với các thuộc tính tương tự
            return new FoodOrder
            {
                Code = model.Code,
                UserName = model.UserName,
                PlaceCode = model.PlaceCode,
                ActionType = model.ActionType,
                OrderDate = model.OrderDate,
                CreateDate = model.CreateDate,
                MealType = model.MealType,
                Total = model.Total,
                Status = model.Status,
                FullName = model.FullName,
                DepartCode = model.DepartCode,
                DiningTime = model.DiningTime,
                Details = model.Details.Select(d => new FoodOrderDetail
                {
                    Food = d.Food,
                    Quantity = d.Quantity
                }).ToList()
            };
        }
        public IQueryable<FoodOrder> QueryPdfList(int page = 1, int pageSize = 550,
                                        string search = null, string code = null,
                                         string creator = null, DateTime? from = null, DateTime? to = null,
                                         MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null, string supplierCode = "")
        {
            var query = GetDataExcel(page, pageSize, search, code, creator, from, to,
                mealType, actionType, status, supplierCode);
            // Duyệt qua các kết quả và tăng số lượng FoodOrders theo Quantity
            var expandedOrders = new List<FoodOrder>();
            try
            {
                // Lọc danh sách có Quantity <= 1
                var queryQuantityLessOne = query
                    .Where(t => t.Details.Any(d => d.Quantity <= 1));
                expandedOrders.AddRange(queryQuantityLessOne.ToList());

                // Lọc danh sách có Quantity > 1
                var queryQuantityThanOne = query
                    .Where(t => t.Details.Any(d => d.Quantity > 1));
                if (queryQuantityThanOne.Any())
                    foreach (var order in query.ToList())
                    {
                        foreach (var detail in order.Details)
                        {
                            // Tạo nhiều bản sao của `FoodOrder` theo số lượng `Quantity`
                            if (detail.Quantity > 1)
                                for (int i = 0; i < detail.Quantity; i++)
                                {
                                    //var clonedOrder = CloneFoodOrder(order,detail); // Tạo bản sao của `FoodOrder`
                                    //expandedOrders.Add(clonedOrder);
                                    expandedOrders.Add(order);
                                }
                        }
                    }
            }
            catch
            {
                return query;
            }



            return expandedOrders.AsQueryable(); // Trả về kết quả dưới dạng IQueryable
        }

        [HttpGet("pdfList")]
        public async Task<IActionResult> ExportPdfMulti(int page = 1, int pageSize = 550,
       string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
       MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null, string supplierCode = "")
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // if (!(admin || adminDepart))
                // {
                //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                // }

                var bills = QueryPdfList(page, pageSize, search, code, creator, from, to,
                mealType, actionType, status, supplierCode).OrderBy(t => t.Details.Count).ToList();
                if (bills.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        DateFrom = from,
                        DateTo = to
                    });
                }

                // Tạo tài liệu PDF
                PdfDocument document = new PdfDocument();
                PdfPage pdfPage = document.AddPage(); // Thêm một trang mới
                XGraphics gfx = XGraphics.FromPdfPage(pdfPage);
                XFont fontTitle = new XFont("DFKai-SB", 14, XFontStyle.Bold);
                XFont fontContent = new XFont("DFKai-SB", 11, XFontStyle.Regular);

                // Vị trí dòng hiện tại trên trang
                int yPosition = 25; // cách phía mép trên của giấy
                int xPosition = 40;
                int billWidth = (int)(pdfPage.Width / 3) - 20; // Chiều rộng mỗi bill
                int initialYPosition = yPosition; // Lưu vị trí y ban đầu

                // Phương thức chia chuỗi thành nhiều dòng nếu quá dài
                List<string> SplitTextToFit(string text, XFont font, XGraphics gfx, double maxWidth)
                {
                    List<string> lines = new List<string>();
                    string[] words = text.Split(' ');
                    string currentLine = "";

                    foreach (var word in words)
                    {
                        string testLine = (currentLine.Length == 0) ? word : currentLine + " " + word;
                        var size = gfx.MeasureString(testLine, font);

                        if (size.Width > maxWidth)
                        {
                            lines.Add(currentLine);
                            currentLine = word;
                        }
                        else
                        {
                            currentLine = testLine;
                        }
                    }

                    if (!string.IsNullOrEmpty(currentLine))
                    {
                        lines.Add(currentLine);
                    }

                    return lines;
                }

                for (int i = 0; i < bills.Count; i++)
                {
                    var bill = bills[i];

                    // Kiểm tra nếu cần thêm trang mới
                    if (yPosition > pdfPage.Height - 100)
                    {
                        // Thêm trang mới vào tài liệu
                        pdfPage = document.AddPage();
                        gfx = XGraphics.FromPdfPage(pdfPage);
                        yPosition = 25; // Đặt lại vị trí dòng cho trang mới
                        xPosition = 40; // Đặt lại vị trí cột cho trang mới
                    }

                    var typeMealName = (bill.MealType == MealType.Breakfast) ? "早餐" : (bill.MealType == MealType.Lunch) ? "午餐" : "晚餐";
                    var placeName = (bill.ActionType == ActionType.Internal) ? "內用招待所" : "外帶";
                    var products = string.Join(", ", bill.Details.Select(t => t.Food.NameTw).ToList());
                    products = bill.Details.Count > 1 ? string.Format("菜名： {0}", products) : string.Format("菜名：{0}", products);

                    if (bill.Place != null && !bill.Place.IsDefault)
                    {
                        placeName = string.Format("{0}{1}", bill.Place.Code, bill.Place.NameTw);
                    }

                    // Vẽ thông tin hóa đơn
                    gfx.DrawString($"人員代號：{bill.UserName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18; // Giảm khoảng cách giữa các dòng
                    gfx.DrawString($"姓名：{bill.FullName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"日期：{bill.OrderDate.ToString("yyyy-MM-dd")} {bill.DiningTime}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"餐別：{typeMealName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"用餐地點：{placeName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;

                    // Chia sản phẩm thành nhiều dòng nếu quá dài
                    var productLines = SplitTextToFit(products, fontContent, gfx, billWidth);
                    foreach (var line in productLines)
                    {
                        gfx.DrawString(line, fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                        yPosition += 18;
                    }

                    gfx.DrawString($"-----------------", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);

                    // Tăng dòng trống giữa các bill
                    yPosition += 18;

                    // Điều chỉnh vị trí x cho bill tiếp theo
                    if ((i + 1) % 3 == 0)
                    {
                        yPosition += 18; // Giảm khoảng cách giữa các dòng bill
                        xPosition = 40; // Đặt lại vị trí x
                    }
                    else
                    {
                        yPosition -= 126; // Đặt lại yPosition cho dòng tiếp theo
                        xPosition += billWidth + 20; // Di chuyển vị trí x cho bill tiếp theo
                    }
                }

                // Lưu tài liệu PDF vào memory stream
                MemoryStream stream = new MemoryStream();
                document.Save(stream, false);
                stream.Position = 0;

                // Trả về tệp PDF dưới dạng phản hồi HTTP
                return File(stream.ToArray(), "application/pdf", $"order-list-{DateTime.Now.ToString("yyyy-MM-dd-HHmm")}.pdf");
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }


        [HttpGet("pdfList1")]
        public async Task<IActionResult> ExportPdfMulti1(int page = 1, int pageSize = 550,
               string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
               MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                }

                var bills = GetDataExcel(page, pageSize, search, code, creator, from, to,
                mealType, actionType, status).ToList();
                if (bills.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        DateFrom = from,
                        DateTo = to
                    });
                }

                // Tạo tài liệu PDF
                PdfDocument document = new PdfDocument();
                PdfPage pdfPage = document.AddPage(); // Thêm một trang mới
                XGraphics gfx = XGraphics.FromPdfPage(pdfPage);
                XFont fontTitle = new XFont("DFKai-SB", 14, XFontStyle.Bold);
                XFont fontContent = new XFont("DFKai-SB", 11, XFontStyle.Regular);

                // Vị trí dòng hiện tại trên trang
                int yPosition = 25; // cách phía mép trên của giấy
                int xPosition = 40;
                int billWidth = (int)(pdfPage.Width / 3) - 20; // Chiều rộng mỗi bill
                int initialYPosition = yPosition; // Lưu vị trí y ban đầu

                for (int i = 0; i < bills.Count; i++)
                {
                    var bill = bills[i];

                    // Kiểm tra nếu cần thêm trang mới
                    if (yPosition > pdfPage.Height - 100)
                    {
                        // Thêm trang mới vào tài liệu
                        pdfPage = document.AddPage();
                        gfx = XGraphics.FromPdfPage(pdfPage);
                        yPosition = 25; // Đặt lại vị trí dòng cho trang mới
                        xPosition = 40; // Đặt lại vị trí cột cho trang mới
                    }

                    var typeMealName = (bill.MealType == MealType.Breakfast) ? "早餐" : (bill.MealType == MealType.Lunch) ? "午餐" : "晚餐";
                    var placeName = (bill.ActionType == ActionType.Internal) ? "內用招待所" : "外帶";
                    var products = string.Join(", ", bill.Details.Select(t => t.Food.NameTw).ToList());
                    //place
                    if (bill.Place != null && !bill.Place.IsDefault)
                    {
                        placeName = string.Format("{0}{1}", bill.Place.Code, bill.Place.NameTw);
                    }

                    // Vẽ thông tin hóa đơn
                    gfx.DrawString($"人員代號：{bill.UserName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18; // Giảm khoảng cách giữa các dòng
                    gfx.DrawString($"姓名：{bill.FullName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"日期：{bill.OrderDate.ToString("yyyy-MM-dd")} {bill.DiningTime}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"餐別：{typeMealName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"用餐地點：{placeName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"菜名：{products}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"-----------------", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);

                    // Tăng dòng trống giữa các bill
                    yPosition += 18;

                    // Điều chỉnh vị trí x cho bill tiếp theo
                    if ((i + 1) % 3 == 0)
                    {
                        yPosition += 18; // Giảm khoảng cách giữa các dòng bill
                        xPosition = 40; // Đặt lại vị trí x
                    }
                    else
                    {
                        yPosition -= 126; // Đặt lại yPosition cho dòng tiếp theo
                        xPosition += billWidth + 20; // Di chuyển vị trí x cho bill tiếp theo
                    }
                }


                // Lưu tài liệu PDF vào memory stream
                MemoryStream stream = new MemoryStream();
                document.Save(stream, false);
                stream.Position = 0;

                // Trả về tệp PDF dưới dạng phản hồi HTTP
                //return File(stream.ToArray(), "application/pdf", "multiple_bills.pdf");
                return File(stream.ToArray(), "application/pdf", $"order-list-{DateTime.Now.ToString("yyyy-MM-dd-HHmm")}.pdf");
                //return Success();
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpGet("excelEveryDay")]
        public async Task<IActionResult> ExportExcelQuantity(int page = 1, int pageSize = 550,
                      string search = null, string code = null, string creator = null, DateTime? myDate = null,
                      int mealType = 1, ActionType? actionType = null, StatusOrder? status = null, string supplierCode = "")
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if (!(admin || adminDepart))
                // {
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                // if (!from.HasValue)
                // {
                //     from = (DateTime.Now).AddDays(-1);
                // }
                if (!myDate.HasValue)
                {
                    myDate = DateTime.Now;
                }

                var query = FormatFoodDayQuantitySQL(myDate.Value.ToString("yyyy-MM-dd"), mealType, supplierCode).ToList();
                if (!query.Any())
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        MyDate = myDate
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = "food-every-day" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ".xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        //worksheet.Range("A1:G1").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");
                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        // worksheet.Range("A1:F1").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        // worksheet.Range("A1:F1").Style.Border.BottomBorderColor = XLColor.Gray;
                        // worksheet.Range("A1:F2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        // worksheet.Range("A1:F2").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 4) + ":H" + (query.Count + 4)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 4) + ":H" + (query.Count + 4)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A1:H" + (query.Count + 1)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A1:H" + (query.Count + 1)).Style.Border.RightBorderColor = XLColor.Gray;
                        worksheet.Range("A1:H" + (query.Count + 1)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A1:H" + (query.Count + 1)).Style.Border.BottomBorderColor = XLColor.Gray;

                        //title
                        // worksheet.Range("A1:E1").Merge();
                        // worksheet.Range("B2:E2").Merge();
                        //worksheet.Range("C2:M2").Merge();
                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        // worksheet.Range("A3:A4").Merge();
                        // worksheet.Range("B3:C3").Merge();
                        // worksheet.Range("D3:D4").Merge();
                        // worksheet.Range("E3:F3").Merge();
                        // worksheet.Range("G3:G4").Merge();

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 17;
                        worksheet.Column(2).Width = 50;
                        worksheet.Column(3).Width = 15;
                        worksheet.Column(4).Width = 25;
                        worksheet.Column(5).Width = 25;
                        worksheet.Column(6).Width = 10;
                        worksheet.Column(7).Width = 10;
                        worksheet.Column(8).Width = 18;

                        //worksheet.Row(3).Height = 50;

                        //header
                        worksheet.Range("A1:H1").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A1:H1").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        //center content
                        worksheet.Range("A2:A" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A2:A" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        worksheet.Range("C2:C" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("C2:C" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B2:B" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("B2:B" + (query.Count + 3)).Style.Font.FontSize = 12;
                        worksheet.Range("C2:C" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("C2:C" + (query.Count + 3)).Style.Font.FontSize = 12;
                        worksheet.Range("E2:E" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("E2:E" + (query.Count + 3)).Style.Font.FontSize = 12;

                        // var b2 = worksheet.Cells("B1");
                        // b2.Value = "日期:" + DateTime.Now.ToString("yyyy/MM/dd");
                        // b2.Style.Font.FontName = "台塑體";
                        // b2.Style.Font.FontSize = 14;
                        // b2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

                        var a3 = worksheet.Cells("A1");
                        a3.Value = "日期";//"項文";
                        a3.Style.Font.FontName = "台塑體";
                        a3.Style.Font.FontSize = 12;
                        a3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        a3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        a3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");


                        var bb = worksheet.Cells("B1");
                        bb.Value = "地點代碼"; // Ngày đặt\n訂購日期
                        bb.Style.Font.FontName = "台塑體";
                        bb.Style.Font.FontSize = 12;
                        bb.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        bb.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        bb.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var b3 = worksheet.Cells("C1");
                        b3.Value = "膳食"; // Ngày đặt\n訂購日期
                        b3.Style.Font.FontName = "台塑體";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        b3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var c3 = worksheet.Cells("D1");
                        c3.Value = "越南菜名"; //Mã đơn \n代碼訂單
                        c3.Style.Font.FontName = "台塑體";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;
                        c3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        c3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var d3 = worksheet.Cells("E1");
                        d3.Value = "台灣菜名"; //Nhân viên\n人員代號
                        d3.Style.Font.FontName = "台塑體";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;
                        d3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        d3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        d3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var e3 = worksheet.Cells("F1");
                        e3.Value = "內用";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        e3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        e3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        e3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var f1 = worksheet.Cells("G1");
                        f1.Value = "外帶"; //Thành tiền\n支付
                        f1.Style.Font.FontName = "台塑體";
                        f1.Style.Font.FontSize = 12;
                        f1.Style.Alignment.WrapText = true;
                        f1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        f1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        f1.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var g1 = worksheet.Cells("H1");
                        g1.Value = "訂購總數量"; //Thành tiền\n支付
                        g1.Style.Font.FontName = "台塑體";
                        g1.Style.Font.FontSize = 12;
                        g1.Style.Alignment.WrapText = true;
                        g1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        g1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        g1.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");
                        //total
                        decimal totalQuantityHere = 0;
                        decimal totalQuantityOut = 0;
                        decimal totalTotalQuantity = 0;

                        //Content
                        var startRow = 1;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + startRow;
                            //var mealTypeFound = query[index - 1].MealType;
                            var displayPlace = string.Format("{0}-{1}", query[index - 1].PlaceCode, query[index - 1].PlaceNameTw);
                            worksheet.Cell(endRow, 1).Value = query[index - 1].FoodDate.ToString("yyyy-MM-dd");
                            worksheet.Cell(endRow, 2).Value = displayPlace;
                            worksheet.Cell(endRow, 3).Value = mealType == 1 ? "早餐" : mealType == 2 ? "午餐" : "晚餐";
                            worksheet.Cell(endRow, 4).Value = query[index - 1].FoodNameVi;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].FoodNameTw;
                            worksheet.Cell(endRow, 6).Value = query[index - 1].QuantityHere;
                            worksheet.Cell(endRow, 7).Value = query[index - 1].QuantityOut;
                            worksheet.Cell(endRow, 8).Value = query[index - 1].TotalQuantity;
                            totalQuantityHere += query[index - 1].QuantityHere;
                            totalQuantityOut += query[index - 1].QuantityOut;
                            totalTotalQuantity += query[index - 1].TotalQuantity;
                        }
                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("D" + endRow + ":E" + endRow).Merge();
                        var tt1 = worksheet.Cells("D" + endRow);
                        tt1.Value = "Total:";
                        tt1.Style.Font.FontName = "Times New Roman";
                        tt1.Style.Font.FontSize = 12;
                        tt1.Style.Font.FontColor = XLColor.Red;
                        tt1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tt1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //worksheet.Cell(endRow, 1).Value = index; 
                        worksheet.Cell(endRow, 6).Value = string.Format("'{0}", totalQuantityHere);
                        worksheet.Cell(endRow, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        worksheet.Cell(endRow, 7).Value = string.Format("'{0}", totalQuantityOut);
                        worksheet.Cell(endRow, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        worksheet.Cell(endRow, 8).Value = string.Format("'{0}", totalTotalQuantity);
                        worksheet.Cell(endRow, 8).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

                        endRow = endRow + 1;
                        worksheet.Range("E" + endRow + ":E" + endRow).Merge();
                        worksheet.Range("F" + endRow + ":H" + endRow).Merge();

                        var tt = worksheet.Cells("E" + endRow);
                        tt.Value = "合計：";
                        tt.Style.Font.FontName = "台塑體";
                        tt.Style.Font.FontSize = 12;
                        tt.Style.Font.FontColor = XLColor.Red;
                        tt.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tt.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //worksheet.Cell(endRow, 1).Value = index;
                        worksheet.Cell(endRow, 6).Value = string.Format("'{0}", query.Count);
                        worksheet.Cell(endRow, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);

                        worksheet.Range("D" + (endRow + 1) + ":E" + (endRow + 1)).Merge();
                        worksheet.Range("F" + (endRow + 1) + ":H" + (endRow + 1)).Merge();

                        var tg = worksheet.Cells("D" + (endRow + 1));
                        tg.Value = "出日期：";
                        tg.Style.Font.FontName = "台塑體";
                        tg.Style.Font.FontSize = 12;
                        tg.Style.Font.FontColor = XLColor.Red;
                        tg.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tg.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        worksheet.Cell(endRow + 1, 6).Value = string.Format("{0}", DateTime.Now.ToString("yyyy/MM/dd HH:mm"));
                        worksheet.Cell(endRow + 1, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
                        using (var stream = new MemoryStream())
                        {
                            workbook.SaveAs(stream);
                            var content = stream.ToArray();
                            return File(content, contentType, fileName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    return Error();
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }



        /// <summary>
        /// Thời gian dùng bữa
        /// </summary>
        /// <returns></returns>
        public string GetMealType(MealType mealType)
        {
            string data = "xx:xx";
            switch (mealType)
            {
                case MealType.Breakfast:
                    data = options.GetOption<string>("GetBreakfast", "700");
                    break;
                case MealType.Lunch:
                    data = options.GetOption<string>("GetLunch", "1130");
                    break;
                case MealType.Dinner:
                    data = options.GetOption<string>("GetDinner", "1730");
                    break;
            }
            data = data.Trim();
            // Thêm '0' vào đầu nếu chuỗi có 3 ký tự
            data = (data.Length == 3) ? "0" : "" + data;
            return $"{data.Substring(0, 2)}:{data.Substring(2, 2)}";
        }


        [HttpGet("testPdf")]
        public async Task<IActionResult> ExportPdfMulti()
        {
            PdfDocument document = new PdfDocument();
            PdfPage pdfPage = document.AddPage();
            XGraphics gfx = XGraphics.FromPdfPage(pdfPage);


            XFont fontTitle = new XFont("DFKai-SB", 14, XFontStyle.Bold);
            XFont fontContent = new XFont("DFKai-SB", 12, XFontStyle.Regular);

            gfx.DrawString("黎國煌", fontTitle, XBrushes.Black, new XRect(0, 0, pdfPage.Width, pdfPage.Height), XStringFormats.TopCenter);
            gfx.DrawString("这是内容", fontContent, XBrushes.Black, new XRect(0, 20, pdfPage.Width, pdfPage.Height), XStringFormats.TopLeft);

            // Lưu tài liệu PDF
            //string filename = "D:/PHP/xample.pdf";
            MemoryStream stream = new MemoryStream();
            document.Save(stream, false);
            stream.Position = 0;

            // Trả về tệp PDF dưới dạng phản hồi HTTP
            //return File(stream.ToArray(), "application/pdf", "multiple_bills.pdf");
            return File(stream.ToArray(), "application/pdf", $"order-list-{DateTime.Now.ToString("yyyy-MM-dd-HHmm")}.pdf");

            return Success();
        }

        [HttpGet("excelOld")]
        public async Task<IActionResult> ExportExcelOld(int page = 1, int pageSize = 550,
               string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
               MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null)
        {
            try
            {
                // var date = DateTime.Now.Date;//neu khong co thi lay ngay hien tai
                // if (!string.IsNullOrEmpty(dateSend))
                // {
                //     date = DateTime.Parse(dateSend);
                // }
                if (!from.HasValue)
                {
                    from = (DateTime.Now).AddDays(-1);
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }

                var query = GetDataExcel(page, pageSize, search, code, creator, from, to, mealType, actionType, status).ToList();
                if (query.Count == 0)
                {
                    return Ok(new
                    {
                        Notify = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        DateFrom = from,
                        DateTo = to
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Order.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:E2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A2:E2").Style.Border.BottomBorderColor = XLColor.Gray;
                        worksheet.Range("A3:E3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:E3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 3) + ":E" + (query.Count + 3)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 3) + ":E" + (query.Count + 3)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A3:A" + (query.Count + 3)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:A" + (query.Count + 3)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("E3:E" + (query.Count + 3)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("E3:E" + (query.Count + 3)).Style.Border.RightBorderColor = XLColor.Gray;

                        // //thin title
                        worksheet.Range("A3:E3").Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:E3").Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("B3:E3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("B3:E3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A4:E" + (query.Count + 3)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A4:E" + (query.Count + 3)).Style.Border.LeftBorderColor = XLColor.Gray;

                        //title
                        worksheet.Range("A1:E1").Merge();
                        worksheet.Range("B2:E2").Merge();
                        //worksheet.Range("C2:M2").Merge();
                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        // worksheet.Range("A3:A4").Merge();
                        // worksheet.Range("B3:C3").Merge();
                        // worksheet.Range("D3:D4").Merge();
                        // worksheet.Range("E3:F3").Merge();
                        // worksheet.Range("G3:G4").Merge();

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 20;
                        worksheet.Column(3).Width = 18;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 18;

                        worksheet.Row(3).Height = 50;

                        //center content
                        worksheet.Range("A3:D" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A3:D" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B3:B26").Style.Font.FontName = "台塑體";
                        worksheet.Range("B3:B26").Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "BÁO CÁO SUẤT ĂN";
                        r1.Style.Font.FontName = "Times New Roman";// "台塑體";
                        r1.Style.Font.FontSize = 22;
                        r1.Style.Font.Underline = XLFontUnderlineValues.Single;
                        r1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        r1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var b2 = worksheet.Cells("B2");
                        b2.Value = "日期:" + DateTime.Now.ToString("yyyy/MM/dd");
                        b2.Style.Font.FontName = "台塑體";
                        b2.Style.Font.FontSize = 14;
                        b2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

                        var a3 = worksheet.Cells("A3");
                        a3.Value = "項次 ";//"項文";
                        a3.Style.Font.FontName = "台塑體";
                        a3.Style.Font.FontSize = 12;


                        var b3 = worksheet.Cells("B3");
                        b3.Value = "Ngày đặt\n訂購日期"; // "廠處別";
                        b3.Style.Font.FontName = "台塑體";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var c3 = worksheet.Cells("C3");
                        c3.Value = "Mã đơn \n代碼訂單";
                        c3.Style.Font.FontName = "台塑體";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;
                        c3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var d3 = worksheet.Cells("D3");
                        d3.Value = "Nhân viên\n人員代號";
                        d3.Style.Font.FontName = "台塑體";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;

                        var e3 = worksheet.Cells("E3");
                        e3.Value = "Thành tiền\n支付";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        e3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        //

                        //Content
                        var startRow = 2;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].OrderDate.ToString("yyyy-MM-dd HH:mm");
                            worksheet.Cell(endRow, 3).Value = query[index - 1].Code;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].UserName;
                            //worksheet.Cell(endRow, 3).Value = query[index - 1].FullName;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].Total;
                        }
                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("B" + endRow + ":C" + endRow).Merge();
                        worksheet.Range("D" + endRow + ":E" + endRow).Merge();

                        worksheet.Range("B" + (endRow + 1) + ":C" + (endRow + 1)).Merge();
                        worksheet.Range("D" + (endRow + 1) + ":E" + (endRow + 1)).Merge();

                        var tt = worksheet.Cells("B" + endRow);
                        tt.Value = "合計：";
                        tt.Style.Font.FontName = "台塑體";
                        tt.Style.Font.FontSize = 12;
                        tt.Style.Font.FontColor = XLColor.Red;
                        tt.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tt.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //worksheet.Cell(endRow, 1).Value = index;
                        worksheet.Cell(endRow, 4).Value = string.Format("'{0}", query.Count);

                        var tg = worksheet.Cells("B" + (endRow + 1));
                        tg.Value = "時間：";
                        tg.Style.Font.FontName = "台塑體";
                        tg.Style.Font.FontSize = 12;
                        tg.Style.Font.FontColor = XLColor.Red;
                        tg.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tg.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        worksheet.Cell(endRow + 1, 4).Value = string.Format("{0} - {1}", from.Value.ToString("yyyy/MM/dd"), to.Value.ToString("yyyy/MM/dd"));

                        using (var stream = new MemoryStream())
                        {
                            workbook.SaveAs(stream);
                            var content = stream.ToArray();
                            return File(content, contentType, fileName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    return Error();
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }


    }
    public class Bill
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public DateTime Date { get; set; }
    }



    public class CustomFontResolver : IFontResolver
    {
        private readonly string _fontPath;

        public CustomFontResolver(string fontPath)
        {
            _fontPath = fontPath;
        }

        public byte[] GetFont(string faceName)
        {
            if (faceName.Equals("DFKai-SB", StringComparison.OrdinalIgnoreCase))
            {
                return File.ReadAllBytes(_fontPath);
            }
            return null;
        }

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            return new FontResolverInfo("DFKai-SB", isBold, isItalic);
        }

        public string DefaultFontName => "DFKai-SB";
    }



}