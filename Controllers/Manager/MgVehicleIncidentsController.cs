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
using Microsoft.AspNetCore.Hosting;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class MgVehicleIncidentsController : BaseController
    {
        private readonly IWebHostEnvironment _env;
        public MgVehicleIncidentsController(IWebHostEnvironment env)
        {
            _env = env;
        }
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null, DateTime? createDate = null)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 13);
                var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                var query = db.MgVehicleIncidents.Include(t => t.MgVehicle)
                .Where(t => admin || t.Creator == userName).AsNoTracking();

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Creator.Contains(search.ToUpper())
                || t.Code.Contains(search.ToUpper()) || t.Creator.Contains(search))
                                //  && (string.IsNullOrWhiteSpace(departCode) || t.DepartCostBearing == departCode || t.DepartShipping == departCode)
                                ).AsNoTracking();
                //#Total
                var total = await query.CountAsync();
                if (createDate.HasValue)
                {
                    query = query.Where(t => t.CreateDate.Date == createDate.Value.Date);
                }
                query = query.OrderByDescending(t => t.CreateDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatMgVehicleIncident(query).ToListAsync();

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
        public async Task<IActionResult> Create([FromBody] MgVehicleIncidentBody model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 13);
                if (!(admin || adminDepart))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Bạn không có quyền thực hiện thao tác này"
                    });
                }

                if (db.MgVehicleIncidents.Any(t => t.Code == model.Code && t.CreateDate.Date == DateTime.Now.Date))
                {
                    return Error(new
                    {
                        error = true,
                        Message = model.Code + " đã báo bất thường cho xe này rồi"
                    });
                }

                var vehicle = db.MgVehicles.FirstOrDefault(t => t.Code == model.Code);
                if (vehicle == null)
                {
                    return Error(new
                    {
                        error = true,
                        Message = model.Code + " không có trong hệ thống"
                    });
                }

                var obj = new MgVehicleIncident
                {
                    Code = model.Code,
                    Description = model.Description,
                    ImageUrl = model.ImageUrl,
                    CreateDate = DateTime.Now,//model.CreateDate,
                    Flag = model.Flag,
                    Creator = CurrentUserName,
                    CreatorName = CurrentUser.FullName,
                    VehicleType = vehicle.VehicleType
                };

                db.MgVehicleIncidents.Add(obj);
                await db.SaveChangesAsync();
                //
                try
                {
                    if (model.Flag != "1")
                    {
                        var notifyUsers = db.Users.Where(t => vehicle.UserName == t.UserName);
                        if (notifyUsers.Any())
                        {
                            await SendNotificationAsync("FHS thông báo",
                                    string.Format("Phòng quản lý cảnh báo chủ xe {0} có bất thường, xin hãy truy cập APP để xem chi tiết", vehicle.Code),
                                    string.Format("vehicle/{0}", vehicle.Code),
                                    notifyUsers.Select(t => t.Id).Distinct().ToArray());
                        }
                        //send note
                        string content = string.Format("<b>Phòng quản lý cảnh báo cho chủ xe {0} có bất thường. truy cập APP FHS VN để xem nội dung.</b><br/>- Bước 1: Mở app FHS VN <br/>- Bước 2: Tìm kiếm <code>{0}</code>", vehicle.Code);
                        await SendNoteAsync(vehicle.UserName + "@vnfpg", "[FHS] Phòng quản lý cảnh báo " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), content);

                    }
                }
                catch { }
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
        public async Task<IActionResult> Update(int id, [FromBody] MgVehicleIncident model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 13);
                var found = await db.MgVehicleIncidents.FirstOrDefaultAsync(t => t.Id == id);

                if (found != null)
                {
                    //#2save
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

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 13);

                var found = await db.MgVehicleIncidents.FirstOrDefaultAsync(t => t.Id == id);


                if (found != null)
                {
                    if (!string.IsNullOrWhiteSpace(found.ImageUrl))
                        uploadService.DeleteFileByUrl(found.ImageUrl);
                    db.MgVehicleIncidents.Remove(found);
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

        [HttpPost("flag")] //cập nhật trạng thái
        public async Task<IActionResult> UpdateStatus([FromBody] MgVehicleIncidentFlagBody model)
        {
            try
            {
                var found = await db.MgVehicleIncidents.FirstOrDefaultAsync(t => t.Id == model.Id);

                if (found != null)
                {
                    found.Flag = model.Flag;

                    await db.SaveChangesAsync();
                    //
                    try
                    {
                        if (model.Flag != "1")
                        {
                            var vehicle = db.MgVehicles.FirstOrDefault(t => t.Code == found.Code);
                            if (vehicle != null)
                            {
                                var notifyUsers = db.Users.Where(t => vehicle.UserName == t.UserName);
                                if (notifyUsers.Any())
                                {
                                    await SendNotificationAsync("FHS thông báo",
                                            string.Format("Phòng quản lý cảnh báo chủ nhân xe {0} có bất thường, xin hãy truy cập APP để xem chi tiết", vehicle.Code),
                                            string.Format("vehicle/{0}", vehicle.Code),
                                            notifyUsers.Select(t => t.Id).Distinct().ToArray());
                                }
                                //send note
                                string content = string.Format("<b>Phòng quản lý cảnh báo cho chủ xe {0} có bất thường. truy cập APP FHS VN để xem nội dung.</b><br/>- Step 1: Open FHS VN <br/>- Step 2: search code <code>{0}</code>", vehicle.Code);
                                await SendNoteAsync(vehicle.UserName + "@vnfpg", "FHS thông báo " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), content);
                            }
                        }
                    }
                    catch { }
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
                    Detail = ex
                });
            }
        }
    }

}