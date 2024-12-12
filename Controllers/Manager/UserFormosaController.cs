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
    public class UserFormosaController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string userName = null, bool sort = false)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);

                // string currentDepart = CurrentUser.DepartmentCode;
                // var found = db.UserFormosa.FirstOrDefault(t => t.UserName == userName);
                // if (found != null)
                // {
                //     currentDepart = found.DepartmentCode;
                // }
                var query = db.UserFormosa.Where(t => (string.IsNullOrWhiteSpace(search) || t.UserName.Contains(search)
                || t.DepartmentCode.Contains(search) || t.Duty.Contains(search) || t.Supervisor.Contains(search)
                //|| t.SignerSenior.Contains(search) || t.SignerSeniorName.Contains(search)
                )
                && (string.IsNullOrWhiteSpace(userName) || t.UserName.Contains(userName))).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (sort)
                {
                    query = query.OrderBy(t => t.UserName);
                }
                else
                    query = query.OrderByDescending(t => t.UserName);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatUserFormosa(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, userName, sort);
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

        [HttpGet("current")] //Nếu userName = null thì lấy thông tin của người hiện tại
        public async Task<IActionResult> GetCurrent(string userName = null)
        {
            try
            {
                var found = await FormatUserFormosa(db.UserFormosa.Where(t => t.UserName == (string.IsNullOrWhiteSpace(userName) ? CurrentUser.UserName : userName))).FirstOrDefaultAsync();
                if (found != null)
                {
                    return Ok(found);
                }
                return Error("Not found");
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
        public async Task<IActionResult> Create([FromBody] UserFormosa model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        Message = "Mã nhân viên chưa được nhập"
                    });
                }

                string supervisorName = "";
                string signerSeniorName = "";
                if (!string.IsNullOrWhiteSpace(model.Supervisor))
                {
                    var user = await userManager.FindByNameAsync(model.Supervisor);
                    if (user != null)
                    {
                        supervisorName = user.FullName.Length > 10 ? user.FullName.Substring(user.FullName.Length - 10, 10) : user.FullName;
                    }
                    else
                    {
                        return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Supervisor));
                    }
                }
                // if (!string.IsNullOrWhiteSpace(model.SignerSenior))
                // {
                //     var user = await userManager.FindByNameAsync(model.SignerSenior);
                //     if (user != null)
                //     {
                //         signerSeniorName = user.FullName.Length > 10 ? user.FullName.Substring(user.FullName.Length - 10, 10) : user.FullName;
                //     }
                //     else
                //     {
                //         return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.SignerSenior));
                //     }
                // }

                var found = await db.UserFormosa.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                if (found != null)
                {
                    found.DepartmentCode = model.DepartmentCode;
                    found.Duty = model.Duty;
                    found.Supervisor = model.Supervisor;
                    found.SupervisorName = supervisorName;
                    // found.SignerSenior = model.SignerSenior;
                    // found.SignerSeniorName = signerSeniorName;
                }
                else
                {
                    var obj = new UserFormosa
                    {
                        UserName = model.UserName,
                        DepartmentCode = model.DepartmentCode,
                        Duty = model.Duty,
                        Supervisor = model.Supervisor,
                        SupervisorName = supervisorName,
                        // SignerSenior = model.SignerSenior,
                        // SignerSeniorName = signerSeniorName
                    };
                    db.UserFormosa.Add(obj);
                }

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
        public async Task<IActionResult> Update(string code, [FromBody] UserFormosa model)
        {
            try
            {
                var currentDate = DateTime.Now;

                var found = await db.UserFormosa.FirstOrDefaultAsync(t => t.UserName == model.UserName);

                if (found != null)
                {
                    found.DepartmentCode = model.DepartmentCode;
                    found.Duty = model.Duty;
                    found.Supervisor = model.Supervisor;
                    found.SupervisorName = model.SupervisorName;
                    // found.SignerSenior = model.SignerSenior;
                    // found.SignerSeniorName = model.SignerSeniorName;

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
                var found = await db.UserFormosa.FirstOrDefaultAsync(t => t.UserName == code);

                if (found != null && admin)
                {
                    db.UserFormosa.Remove(found);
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