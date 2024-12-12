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
    public class PlacesController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150, string search = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                
                var query = db.Places.Include(t=>t.Orders).Include(t=>t.Customers).Where(t => t.Status == Status.Active &&
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search) || t.Description.Contains(search)
                || t.NameVi.Contains(search) || t.NameTw.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatPlace(query).ToListAsync();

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
                var query = db.Places.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatPlace(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> Create([FromBody] Place model)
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
                db.Places.Add(new Place
                {
                    Code = model.Code,
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    Description = model.Description,
                    IsDefault = model.IsDefault,
                    Status = Status.Active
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
        public async Task<IActionResult> Update(string code, [FromBody] Place model)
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
                var found = db.Places.FirstOrDefault(t=>t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;

                    found.Description = model.Description;
                    found.IsDefault = model.IsDefault;
                    found.Status = model.Status;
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
                var found = db.Places.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    db.Places.Remove(found);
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