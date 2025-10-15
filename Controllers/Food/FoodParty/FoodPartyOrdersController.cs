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
                if (model.MenuId <= 0)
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
                if(found.Status!="1"){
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
    }
}
