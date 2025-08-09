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
using Microsoft.EntityFrameworkCore.Internal;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class MgVehiclesController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                var query = db.MgVehicles.Where(t => admin || adminDepart || t.UserName == userName).AsNoTracking();

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search.ToUpper()) || t.UserName.Contains(search.ToUpper()) || t.OwnerName.Contains(search)
                                 || t.Phone.Contains(search))
                                && (string.IsNullOrWhiteSpace(code) || t.Code == code)
                                // && (string.IsNullOrWhiteSpace(departCode) || t.DepartCostBearing == departCode || t.DepartShipping == departCode)
                                ).AsNoTracking();
                //#Total
                var total = await query.CountAsync();
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatMgVehicle(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, creator);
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
        public async Task<IActionResult> Create([FromBody] MgVehicle model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                if (!(admin || adminDepart))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Bạn không có quyền thực hiện thao tác này"
                    });
                }

                if (db.MgVehicles.Any(t => t.Code == model.Code))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Biển số xe này đã có rồi!"
                    });
                }

                var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                if (user == null)
                {
                    return Error(new
                    {
                        error = true,
                        Message = model.UserName + " không có trong hệ thống!"
                    });
                }

                var obj = new MgVehicle
                {
                    Code = Regex.Replace(model.Code, "[^a-zA-Z0-9]", ""),
                    UserName = model.UserName,
                    OwnerName = user.FullName,
                    Phone = model.Phone,
                    VehicleType = model.VehicleType
                };

                db.MgVehicles.Add(obj);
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
        public async Task<IActionResult> Update(string code, [FromBody] MgVehicle model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                if (!(admin || adminDepart))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Bạn không có quyền thực hiện thao tác này"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "VNW là bắt buộc nhập."
                    });
                }

                var found = await db.MgVehicles.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                    if (user == null)
                    {
                        return Error(new
                        {
                            error = true,
                            Message = model.UserName + " không có trong hệ thống!"
                        });
                    }
                    found.UserName = model.UserName;
                    found.OwnerName = user.FullName;
                    found.Phone = model.Phone;
                    found.VehicleType = model.VehicleType;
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
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);

                var found = await db.MgVehicles.Include(c=>c.Incidents).FirstOrDefaultAsync(t => t.Code == code);


                if (found != null)
                {
                    db.MgVehicleIncidents.RemoveRange(found.Incidents);
                    db.MgVehicles.Remove(found);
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