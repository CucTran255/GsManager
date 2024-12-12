using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.IO;
using System.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class CemsCheckTempsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                //var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                //var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.CemsCheckTemps.Include(t => t.Parent).Include(t => t.Childs).Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                || t.NameVi.Contains(search) || t.NameTw.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatCemsCheckTemp(query).ToListAsync();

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

        [HttpGet("{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var query = db.CemsCheckTemps.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatCemsCheckTemp(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> Create([FromBody] CemsCheckTemp model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.NameVi))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameVi",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Việt)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.NameTw))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameTw",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Đài)"
                    });
                }

                //throw new Exception();
                db.CemsCheckTemps.Add(new CemsCheckTemp
                {
                    Code = model.Code,
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    ParentCode = model.ParentCode,
                    Order = model.Order,
                    
                });
                await db.SaveChangesAsync();
                return Success();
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

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] CemsCheckTemp model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.NameVi))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameVi",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Việt)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.NameTw))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameTw",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Đài)"
                    });
                }
                var found = db.CemsCheckTemps.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;
                    
                    found.ParentCode = model.ParentCode;
                    found.Order = model.Order;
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
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = db.CemsCheckTemps.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    db.CemsCheckTemps.Remove(found);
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

    }
}