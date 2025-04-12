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

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class WeddingsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, bool sort = false)
        {
            try
            {
                var query = db.Weddings.Where(t => (string.IsNullOrWhiteSpace(search) || t.FullName.Contains(search)
                || t.Phone.Contains(search))).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (sort)
                {
                    query = query.OrderBy(t => t.FullName);
                }
                else
                    query = query.OrderByDescending(t => t.JoinDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatWedding(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, sort);
                }
                return Ok(new
                {
                    total = total,
                    items = list,
                });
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


        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Wedding model)
        {
            try
            {
                var obj = new Wedding
                {
                    FullName = model.FullName,
                    Phone = model.Phone,
                    Position = model.Position,
                    Quantity = model.Quantity,
                    JoinDate = DateTime.Now
                };

                db.Weddings.Add(obj);
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        //
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Wedding model)
        {
            try
            {
                var currentDate = DateTime.Now;

                var found = await db.Weddings.FirstOrDefaultAsync(t => t.Id == id);

                if (found != null)
                {
                    found.FullName = model.FullName;
                    found.Phone = model.Phone;

                    await db.SaveChangesAsync();
                    return Success();
                }
                else
                {
                    return Error("Not found!");
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    detail = ex
                });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var found = await db.Weddings.FirstOrDefaultAsync(t => t.Id == id);

                if (found != null && admin)
                {
                    db.Weddings.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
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

}