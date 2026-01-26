//FoodPartyOrders
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/partyOrders")]
    public class FoodPartyOrdersController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50, string search = "", int menuId = 0)
        {
            try
            {
                var query = db.FoodPartyOrders
                              .Where(t => string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                              || menuId == 0 || t.MenuId == menuId)
                              .AsNoTracking();

                //#Total
                var total = await query.CountAsync();
                query = query.OrderByDescending(t => t.CreateDate)
                                      .Skip((page - 1) * pageSize)
                                      .Take(pageSize);

                var list = await FormatFoodPartyOrder(query)
                                      .ToListAsync();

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
                return Error(new { ex.Message, ex });
            }
        }

        [HttpGet("myList")]
        public async Task<IActionResult> MyList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                var query = db.FoodPartyOrders
                              .Where(t => (t.Customer == CurrentUserName) && (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)))
                              .AsNoTracking();

                //#Total
                var total = await query.CountAsync();
                query = query.OrderByDescending(t => t.CreateDate)
                                      .Skip((page - 1) * pageSize)
                                      .Take(pageSize);

                var list = await FormatFoodPartyOrder(query)
                                      .ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await MyList(page - 1, pageSize, search);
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
                return Error(new { ex.Message, ex });
            }
        }

        [HttpGet("getMenu")]
        public async Task<IActionResult> GetMenu(int page = 1, int pageSize = 60, int menuId = 0, string groupCode = "", string search = "")
        {
            try
            {
                var query = db.FoodPartyMenus
                              .Where(t => (menuId == 0 || t.FoodPartyId == menuId)
                              && (string.IsNullOrWhiteSpace(groupCode) || t.GroupCode == groupCode)
                               && (string.IsNullOrWhiteSpace(search) || t.NameVi.Contains(search) || t.NameTw.Contains(search)))
                              .AsNoTracking();

                //#Total
                var total = await query.CountAsync();
                query = query.OrderByDescending(t => t.SortOrder)
                                      .Skip((page - 1) * pageSize)
                                      .Take(pageSize);

                var list = await FormatFoodPartyMenu(query)
                                      .ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await MyList(page - 1, pageSize, search);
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
                return Error(new { ex.Message, ex });
            }
        }


        [HttpGet("{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var found = await db.FoodPartyOrders.FirstOrDefaultAsync(o => o.Code == code);
                if (found == null) return Error("Not found!");
                return Ok(found);
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] FoodPartyOrder model)
        {
            try
            {
                if (model.Quantity <= 0)
                {
                    return Error("Chưa nhập số lượng người");
                }
                if (model.MenuId <= 0 || string.IsNullOrWhiteSpace(model.GroupCode))
                {
                    return Error("Chưa chọn thực đơn");
                }

                if (model.PartyDate.Date < DateTime.Now.Date)
                {
                    return Error("Ngày dùng tiệc không đúng");
                }

                //system 
                model.Customer = CurrentUserName;
                model.CustomerName = CurrentUser.FullName;
                model.Code = DateTime.Now.ToString("yyyMMddHHmm"); // sinh mã đơn hàng
                if (db.FoodPartyOrders.Find(model.Code) != null)
                {
                    model.Code = DateTime.Now.AddMinutes(1).ToString("yyyMMdd-HHmm");
                }
                model.CreateDate = DateTime.Now;
                model.Status = "1"; // default Active
                model.Total = model.Total * model.Quantity;
                db.FoodPartyOrders.Add(model);
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] FoodPartyOrder model)
        {
            try
            {
                var found = await db.FoodPartyOrders.FirstOrDefaultAsync(o => o.Code == code);
                if (found == null) return Error("Not found!");

                // found.Customer = model.Customer;
                // found.CustomerName = model.CustomerName;
                found.Quantity = model.Quantity;
                found.MenuId = model.MenuId;
                found.GroupCode = model.GroupCode;
                found.PartyDate = model.PartyDate;
                found.Total = model.Total;
                found.Status = model.Status;

                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var found = await db.FoodPartyOrders.FirstOrDefaultAsync(o => o.Code == code);
                if (found == null) return Error("Not found!");
                if (found.Status != "1")
                {
                    return Error("Đơn này đã được duyệt vì vậy không thể xóa!");
                }

                db.FoodPartyOrders.Remove(found);
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpPost("status")]
        public async Task<IActionResult> UpdateStatus(string code, string status)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                if (string.IsNullOrWhiteSpace(status))
                {
                    return Error("Không phát hiện được trạng thái mà bạn chọn");
                }

                var found = db.FoodPartyOrders.FirstOrDefault(t => t.Code == code);
                if (found.Status == "4")
                {
                    return Error("Đơn này đã hoàn tất, không thể thay đổi");
                }
                if (found != null)
                {
                    if (!(admin || adminDepart || found.Customer == CurrentUserName))
                    {
                        return Error("Bạn không có quyền thực hiện chức năng này!");
                    }

                    found.Status = status;
                    await db.SaveChangesAsync();
                    try
                    {
                        if (status == "2")
                        {
                            var notifyUsers = db.Users.Where(t => found.Customer == t.UserName);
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

                    var query = db.FoodPartyOrders.Where(t => t.Code == code).AsNoTracking();
                    if (query.Any())
                    {
                        return Ok((await FormatFoodPartyOrder(query).ToListAsync()).FirstOrDefault());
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
    }
}
