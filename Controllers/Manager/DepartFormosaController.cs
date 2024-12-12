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
    public class DepartFormosaController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, bool sort = false)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);

                string currentDepart = CurrentUser.DepartmentCode;
                var found = db.UserFormosa.FirstOrDefault(t => t.UserName == userName);
                if (found != null)
                {
                    currentDepart = found.DepartmentCode;
                }
                var query = db.DepartFormosa.Where(t => (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                || t.NameVi.Contains(search) || t.NameTw.Contains(search) || t.Description.Contains(search))
                && (string.IsNullOrWhiteSpace(code) || t.Code.Contains(code))).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (sort)
                {
                    query = query.OrderBy(t => t.Code);
                }
                else
                    query = query.OrderByDescending(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatDepartFormosa(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, sort);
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
        public async Task<IActionResult> Create([FromBody] DepartFormosa model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Code))
                {
                    return Error(new
                    {
                        Message = "Mã bộ phận chưa được nhập"
                    });
                }

                if (await db.DepartFormosa.AnyAsync(t => t.Code == model.Code))
                {
                    return Error(new
                    {
                        Message = "Mã bộ phận này đã tồn tại"
                    });
                }
                var obj = new DepartFormosa
                {
                    Code = model.Code,
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    Description = model.Description
                };

                db.DepartFormosa.Add(obj);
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
        public async Task<IActionResult> Update(string code, [FromBody] DepartFormosa model)
        {
            try
            {
                var currentDate = DateTime.Now;

                var found = await db.DepartFormosa.FirstOrDefaultAsync(t => t.Code == model.Code);

                if (found != null)
                {
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;
                    found.Description = model.Description;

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

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);
                var found = await db.DepartFormosa.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null && admin)
                {
                    db.DepartFormosa.Remove(found);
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