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
    public class YourUsersController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "", string userName = "")
        {
            var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
            var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
            var adminEnvironmentSafety = CurrentUser.Roles.Any(t => t.RoleId == 8);
            //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
            if (!(admin || adminUser || adminEnvironmentSafety))
            {
                return Error("Bạn không có quyền thực hiện!");
            }

            var query = db.YourUsers.AsNoTracking();

            //#Total
            var total = await query.CountAsync();
            query = query.Where(t =>
            (string.IsNullOrWhiteSpace(userName) || t.UserName.Contains(userName))
            && (string.IsNullOrWhiteSpace(search) || t.UserName.Contains(search) || t.Directs.Contains(search) || t.Chiefs.Contains(search)));

            query = query.OrderBy(t => t.Id);

            //#Size
            query = query.Skip((page - 1) * pageSize).Take(pageSize);
            var list = FormatYourUser(query);
            // var total = FormatSQLUserCustomer((page - 1) * pageSize, pageSize, "", "").Count();
            // var list = FormatSQLUserCustomer((page - 1) * pageSize, pageSize, search, place);

            if (page > 1 && list.Count() == 0)
            {
                return await GetList(page - 1, pageSize, search, userName);
            }
            return Ok(
                new
                {
                    total = total,
                    items = list,
                }
            );
        }

        [HttpGet("{userName}")]
        public async Task<IActionResult> Detail(string userName)
        {
            try
            {
                var query = db.YourUsers.Where(t => t.UserName == userName).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatYourUser(query).ToListAsync()).FirstOrDefault());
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

        [HttpGet("yourUsers")]
        public async Task<IActionResult> GetYourUser()
        {
            try
            {
                return Ok(new
                {
                    items = FormatSQLYourUser(0, 100, CurrentUserName).ToList()
                });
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

        /// <summary>
        /// lấy danh sách chủ quản của người đăng nhập
        /// </summary>
        /// <returns></returns>
        [HttpGet("yourManagers")]
        public async Task<IActionResult> GetYourManagers()
        {
            try
            {
                UserHuResModel user = await GetUserHRofSSOAsync();
                var query = db.Users.Where(t => (user != null) && (t.UserName == user.Manager
                || t.UserName == user.Agent1
                || t.UserName == user.Agent2
                || t.UserName == user.Agent3
                || t.UserName == user.Agent4
                || t.UserName == user.Agent5)).AsNoTracking();
                return Ok(new
                {
                    items = FormatUserSmallInfo(query)
                    //items = FormatSQLYourUser(0, 100, CurrentUserName).ToList()
                });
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

        [HttpPut("autoUpdate")]
        public async Task<IActionResult> UpdateAuto([FromBody] YourUserBody model)
        {
            try
            {
                if (!model.IsDirect.HasValue)
                {
                    return Error("Không xác định được cấp bậc của chủ quản");
                }
                if ((!string.IsNullOrWhiteSpace(model.UserNameUpdate)) && (!db.Users.Any(t => t.UserName == model.UserNameUpdate)))
                {
                    return Error("VNW không tồn tại trong hệ thống\nVNW不存在於系統中");
                }
                var found = await db.YourUsers.FirstOrDefaultAsync(t => t.UserName == CurrentUserName);

                if (found != null)
                {
                    if (model.IsDirect.Value)
                    {
                        if (!string.IsNullOrWhiteSpace(model.UserNameUpdate))
                        {
                            if (found.Directs.Contains(model.UserNameUpdate))
                            {
                                return Error("VNW này đã tồn tại\nVNW已經在您的清單中");
                            }

                            // Kiểm tra nếu 'Directs' là null hoặc rỗng trước khi nối thêm
                            var temps = string.IsNullOrEmpty(found.Directs)
                                        ? model.UserNameUpdate
                                        : model.UserNameUpdate + ";" + found.Directs;

                            var items = temps.Split(';')
                                             .Select(x => x.Trim()) // Đảm bảo không có khoảng trắng thừa
                                             .Distinct(); // Loại bỏ các phần tử trùng lặp

                            found.Directs = string.Join(";", items); // Dùng string.Join để nối lại các phần tử
                        }
                        else if (!string.IsNullOrWhiteSpace(model.UserNameRemove))
                        {
                            if (found.Directs == model.UserNameRemove)
                            {
                                found.Directs = "";
                            }
                            else
                            {
                                // Tách found.Directs thành mảng, loại bỏ phần tử trống và xóa UserName cần loại bỏ
                                var items = found.Directs.Split(';')
                                                         .Where(x => !string.IsNullOrEmpty(x)) // Loại bỏ phần tử trống
                                                         .Where(x => x != model.UserNameRemove) // Loại bỏ UserName cần xóa
                                                         .ToList();

                                // Kiểm tra nếu danh sách còn lại rỗng, gán giá trị mặc định (có thể để trống hoặc giữ nguyên)
                                found.Directs = items.Any()
                                               ? string.Join(";", items) // Nối lại các phần tử còn lại
                                               : found.Directs; // Nếu rỗng, giữ nguyên giá trị ban đầu
                            }
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(model.UserNameUpdate))
                        {
                            if (found.Chiefs.Contains(model.UserNameUpdate))
                            {
                                return Error("VNW này đã tồn tại\nVNW已經在您的清單中");
                            }

                            // Kiểm tra nếu 'Chiefs' là null hoặc rỗng trước khi nối thêm
                            var temps = string.IsNullOrEmpty(found.Chiefs)
                                        ? model.UserNameUpdate
                                        : model.UserNameUpdate + ";" + found.Chiefs;

                            var items = temps.Split(';')
                                             .Select(x => x.Trim()) // Đảm bảo không có khoảng trắng thừa
                                             .Distinct(); // Loại bỏ các phần tử trùng lặp

                            found.Chiefs = string.Join(";", items); // Dùng string.Join để nối lại các phần tử
                        }
                        else if (!string.IsNullOrWhiteSpace(model.UserNameRemove))
                        {
                            if (found.Chiefs == model.UserNameRemove)
                            {
                                found.Chiefs = "";
                            }
                            else
                            {
                                // Tách found.Chiefs thành mảng, loại bỏ phần tử trống và xóa UserName cần loại bỏ
                                var items = found.Chiefs.Split(';')
                                                         .Where(x => !string.IsNullOrEmpty(x)) // Loại bỏ phần tử trống
                                                         .Where(x => x != model.UserNameRemove) // Loại bỏ UserName cần xóa
                                                         .ToList();

                                // Kiểm tra nếu danh sách còn lại rỗng, gán giá trị mặc định (có thể để trống hoặc giữ nguyên)
                                found.Chiefs = items.Any()
                                               ? string.Join(";", items) // Nối lại các phần tử còn lại
                                               : found.Chiefs; // Nếu rỗng, giữ nguyên giá trị ban đầu
                            }
                        }
                    }

                    await db.SaveChangesAsync();
                    //return Success();
                    return Ok(new
                    {
                        found = found,
                        model = model,
                        items = FormatSQLYourUser(0, 100, CurrentUserName).ToList()
                    });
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

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] YourUserBody model)
        {
            try
            {
                if (!model.IsDirect.HasValue)
                {
                    return Error("không xác định được 「值班主管」及「課長」");
                }
                //throw new Exception();
                var found = await db.YourUsers.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                if (found != null)
                {

                }
                else
                {
                    db.YourUsers.Add(new YourUser
                    {
                        UserName = model.UserName,
                        Directs = model.IsDirect.Value ? model.UserNameUpdate : "",
                        Chiefs = model.IsDirect.Value ? "" : model.UserNameUpdate
                    });
                    await db.SaveChangesAsync();
                }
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
        [HttpPut("{userName}")]
        public async Task<IActionResult> Update(string userName, [FromBody] YourUser model)
        {
            try
            {
                var found = await db.YourUsers.FirstOrDefaultAsync(t => t.UserName == userName);

                if (found != null)
                {
                    found.UserName = model.UserName;
                    found.Directs = model.Directs;
                    found.Chiefs = model.Chiefs;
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

        [HttpDelete("{userName}")]
        public async Task<IActionResult> Delete(string userName)
        {
            try
            {
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = await db.YourUsers.Where(t => t.UserName == userName).FirstOrDefaultAsync();
                if (found != null)
                {
                    db.YourUsers.Remove(found);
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