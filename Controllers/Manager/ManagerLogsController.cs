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
    public class ManagerLogController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string userName = null, bool sort = false, string code = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);

                var query = db.ManagerLogs.Where(t => string.IsNullOrWhiteSpace(code) || t.ObjectCode == code).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.UserName.Contains(search)
                || t.Content.Contains(search) || t.ObjectCode.Contains(search)));

                if (sort)
                {
                    query = query.OrderBy(t => t.UserName);
                }
                else
                    query = query.OrderByDescending(t => t.UserName);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerLog(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, userName, sort, code);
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
        public async Task<IActionResult> Create([FromBody] ManagerLog model)
        {
            try
            {
                var obj = new ManagerLog
                {
                    Status = model.Status,
                    Content = model.Content,
                    ObjectCode = model.ObjectCode,
                    UserName = model.UserName,
                    LogTime = model.LogTime
                };
                db.ManagerLogs.Add(obj);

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
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] ManagerLog model)
        {
            try
            {
                var currentDate = DateTime.Now;

                var found = await db.ManagerLogs.FirstOrDefaultAsync(t => t.Id == model.Id);

                if (found != null)
                {
                    found.Status = model.Status;
                    found.Content = model.Content;
                    found.ObjectCode = model.ObjectCode;
                    found.UserName = model.UserName;
                    found.LogTime = model.LogTime;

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
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);
                var found = await db.ManagerLogs.FindAsync(id);

                if (found != null && admin)
                {
                    db.ManagerLogs.Remove(found);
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