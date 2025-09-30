using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/parties")]
    public class FoodPartiesController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50, string search = "", string groupCode = "")
        {
            try
            {
                var query = db.FoodParties
                              .Where(t => (string.IsNullOrWhiteSpace(search) || t.NameVi.Contains(search) || t.NameTw.Contains(search)
                              || t.Description.Contains(search))
                              && (string.IsNullOrWhiteSpace(groupCode) || t.GroupCode.Contains(groupCode)))
                              .AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.Price)
                                      .Skip((page - 1) * pageSize)
                                      .Take(pageSize);
                var list = await FormatFoodParty(query).ToListAsync();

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

        [HttpGet("{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var found = await db.FoodParties.FindAsync(id);
                if (found == null) return Error("Not found!");
                return Ok(found);
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] FoodParty model)
        {
            try
            {
                model.Status = "1"; // default Active
                db.FoodParties.Add(model);
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] FoodParty model)
        {
            try
            {
                var found = await db.FoodParties.FindAsync(id);
                if (found == null) return Error("Not found!");

                found.NameVi = model.NameVi;
                found.NameTw = model.NameTw;
                found.Price = model.Price;
                found.Description = model.Description;
                found.GroupCode = model.GroupCode;
                found.Status = model.Status;

                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var found = await db.FoodParties.FindAsync(id);
                if (found == null) return Error("Not found!");

                db.FoodParties.Remove(found);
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
