using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ClosedXML.Excel;
using GsHoangAnh.Api.Controllers;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/users")]
    public class UsersController : BaseController
    {
        private readonly SignInManager<ApplicationUser> signInManager;

        private readonly RoleManager<Role> roleManager;

        private string defaultLocale;

        private string blockedUsers = "VNW0014502; admin; ADMIN";

        public UsersController(
            RoleManager<Role> roleManager,
            IConfiguration config,
            SignInManager<ApplicationUser> signInManager
        )
        {
            this.roleManager = roleManager;
            this.signInManager = signInManager;

            defaultLocale = config.GetValue<string>("DefaultLocale", "vi");
        }

        //[GsAuthorize(Caps = "User.Manage")]
        public IActionResult NonAction()
        {
            return null;
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var query = db.Users
                .Include(u => u.Roles)
                .ThenInclude(u => u.Role)
                .ThenInclude(u => u.Department)
                .Where(u => u.Id == id).AsNoTracking();
            var user = await FormatUser(query).FirstOrDefaultAsync();
            if (user != null)
            {
                return Ok(user);
            }
            return Error();
        }

        [HttpGet]
        public async Task<IActionResult> GetList(
            int page = 1, int pagesize = 20, string search = "",
            int[] stickyIds = null, int[] excluded = null, IdentityStatus? status = null,
            string departCode = "")
        {
            var admin = CurrentUser.Roles.Any(t => t.RoleId == 1) || CurrentUserName == "VNW0014502";
            var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
            if (!(admin || adminUser))
            {
                return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
            }

            var query = db.Users
                .Include(c => c.Roles)
                .ThenInclude(c => c.Role.Department)
                .Where(t => !blockedUsers.Contains(t.UserName) && (t.UserName.Substring(0, 3) == "VNW" || t.UserName.Substring(0, 1) == "C"))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(item => item.UserName.Contains(search)
                || item.DepartmentCode.Contains(search)
                || item.FullName.Contains(search)
                || item.FullNameVi.Contains(search)
                || item.CardNo.Contains(search)

                || item.DepartmentName.Contains(search)
                || item.Email.Contains(search)
                || item.PhoneNumber.Contains(search));
            }

            if (status.HasValue)
            {
                query = query.Where(item => item.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(departCode))
            {
                query = query.Where(item => item.DepartmentCode.Contains(departCode));
            }

            if (excluded != null && excluded.Any())
            {
                query = query.Where(item => excluded.Contains(item.Id));
            }
            if (stickyIds != null && stickyIds.Any())
            {
                query = query.Where(item => !stickyIds.Contains(item.Id));
            }

            var total = await query.CountAsync();
            query = query.OrderBy(item => item.UserName);
            //query.OrderBy(item => item.Id);

            query = query.Skip((page - 1) * pagesize).Take(pagesize);

            var list = await FormatUser(query, admin ? true : false).ToListAsync();

            if (page > 1 && list.Count == 0)
            {
                return await GetList(page - 1, pagesize, search, stickyIds, excluded, status);
            }

            if (stickyIds != null && page == 1)
            {
                var query2 = db.Users.AsNoTracking().Where(item => stickyIds.Contains(item.Id));
                var list2 = await FormatUser(query2, admin ? true : false).ToListAsync();
                list.AddRange(list2);
            }

            return Ok(new
            {
                total = total,
                items = list
            });
        }

        //sử dụng cho web tìm kiếm nhanh
        [HttpGet("all")]
        public async Task<IActionResult> GetListAll(int page = 1, int pagesize = 20, string search = "")
        {
            var admin = (CurrentUserName == "VNW0014502" || CurrentUserName == "VNW0012055");
            if (!admin)
            {
                return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
            }

            var query = db.Users
                .Where(t => !blockedUsers.Contains(t.UserName) && (t.UserName.Substring(0, 3) == "VNW" || t.UserName.Substring(0, 1) == "C"))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(item => item.UserName.Contains(search)
                || item.DepartmentCode.Contains(search)
                || item.FullName.Contains(search)
                || item.FullNameVi.Contains(search)
                || item.CardNo.Contains(search)

                || item.DepartmentName.Contains(search)
                || item.PhoneNumber.Contains(search));
            }

            var total = await query.CountAsync();
            query = query.OrderBy(item => item.UserName);
            //query.OrderBy(item => item.Id);

            query = query.Skip((page - 1) * pagesize).Take(pagesize);

            var list = await FormatUser(query, CurrentUserName == "VNW0014502").ToListAsync();

            if (page > 1 && list.Count == 0)
            {
                return await GetListAll(page - 1, pagesize, search);
            }

            return Ok(new
            {
                total = total,
                items = list
            });
        }

        [HttpPost]
        //danh cho fhs
        public async Task<IActionResult> Create([FromBody] UserBody user)
        {
            try
            {
                user.UserName = user.UserName.ToUpper();
                if (string.IsNullOrWhiteSpace(user.UserName) || (user.UserName.Substring(0, 3) == "VNW" && user.UserName.Length != 10) || (user.UserName.Substring(0, 1) == "C" && user.UserName.Length != 6))
                {
                    return Error("UserName không được để trống (mã VNW đủ 10 ký tự, mã C đủ 6 ký tự)");
                }
                var found = await db.Users.FirstOrDefaultAsync(t => t.UserName.ToUpper() == user.UserName);
                if (found != null)
                {
                    return Error("UserName này đã có trong hệ thống!");
                }
                // if (string.IsNullOrWhiteSpace(user.FullName))
                // {
                //     user.FullName = string.Format(CurrentLanguage == "vi" ? "{0} {1}" : "{1} {0}", user.LastName, user.FirstName);
                // }

                var appUser = new ApplicationUser
                {
                    UserName = user.UserName,
                    FullName = user.FullName,
                    CompanyCode = "LG",
                    JoinDate = DateTime.Now,
                    Status = IdentityStatus.Active,
                };
                if (!string.IsNullOrWhiteSpace(user.FullNameVi))
                {
                    appUser.FullNameVi = user.FullNameVi;
                }
                if (!string.IsNullOrWhiteSpace(user.Phone))
                {
                    user.Phone = user.Phone?.RegReplace("[^0-9+]", "");
                    appUser.PhoneNumber = user.Phone;
                }
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    appUser.Email = user.Email;
                }
                if (!string.IsNullOrWhiteSpace(user.DepartmentCode))
                {
                    appUser.DepartmentCode = user.DepartmentCode;
                }
                if (!string.IsNullOrWhiteSpace(user.DepartmentName))
                {
                    appUser.DepartmentName = user.DepartmentName;
                }
                //
                if (string.IsNullOrWhiteSpace(user.Password))
                {
                    user.Password = "123456";
                }


                var createResult = await userManager.CreateAsync(appUser, user.Password);

                if (!createResult.Succeeded)
                {
                    return IdentityError(createResult);
                }

                // if (user.RoleIds != null)
                // {
                //     var roles = await db.Roles.Where(item => user.RoleIds.Contains(item.Id)).Select(item => item.Name).ToListAsync();
                //     await userManager.AddToRolesAsync(appUser, roles);
                // }

                //Tự động tạo View List
                //await autoService.AutoCreateViewList(appUser.Id);
                //await AddLogAsync(appUser.Id, LogObject.User, LogType.Create, "Thêm mới tài khoản " + appUser.FullName);
                return Ok(await FormatUser(db.Users.Where(item => item.Id == appUser.Id)).FirstOrDefaultAsync());
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    detail = ex
                });
            }
        }

        [HttpPut("{id}")]
        //[RsAuthorize(Caps = "User.Edit")]
        public async Task<IActionResult> Update(int id, [FromBody] UserBody user)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);

                var found = await userManager.FindByIdAsync(id.ToString());
                bool changed = found.UserName != user.UserName || found.Status != user.Status;

                if (found != null)
                {
                    if (!string.IsNullOrWhiteSpace(user.Email))
                    {
                        if (await db.Users.AnyAsync(u => u.Id != id && u.Email == user.Email))
                        {
                            return Error("Email đã được sử dụng, vui lòng chọn một email khác");
                        }
                        found.Email = user.Email;
                    }
                    if (!string.IsNullOrWhiteSpace(user.Phone))
                    {
                        user.Phone = user.Phone?.RegReplace("[^0-9+]", "");
                        found.PhoneNumber = user.Phone;
                    }
                    if (!string.IsNullOrWhiteSpace(user.FullName))
                        found.FullName = user.FullName;
                    if (!string.IsNullOrWhiteSpace(user.FullNameVi))
                        found.FullNameVi = user.FullNameVi;
                    if (user.Birthday.HasValue)
                        found.Birthday = user.Birthday;
                    if (!string.IsNullOrWhiteSpace(user.IdentityNumber))
                        found.IdentityNumber = user.IdentityNumber;
                    if (user.CardChanged > 0)
                        found.CardChanged = user.CardChanged;
                    if (!string.IsNullOrWhiteSpace(user.CardNo))
                        found.CardNo = user.CardNo;
                    if (!string.IsNullOrWhiteSpace(user.Description))
                        found.Description = user.Description;
                    if (admin)
                        found.Status = user.Status;

                    await userManager.UpdateNormalizedEmailAsync(found);
                    await userManager.UpdateNormalizedUserNameAsync(found);

                    await userManager.UpdateAsync(found);

                    // if (user.RoleIds != null)
                    // {
                    //     var checkedRoles = await db.Roles.Where(r => user.RoleIds.Contains(r.Id)).Select(r => r.Name).ToListAsync();
                    //     var oldRoleIds = await userManager.GetRolesAsync(found);
                    //     var keepRoles = oldRoleIds.Where(r => checkedRoles.Contains(r)).ToList();
                    //     var removeRoles = oldRoleIds.Where(r => !checkedRoles.Contains(r)).ToList();
                    //     var newRoles = checkedRoles.Where(r => !keepRoles.Contains(r)).ToList();

                    //     changed = changed || removeRoles.Any() || newRoles.Any();

                    //     await userManager.RemoveFromRolesAsync(found, removeRoles);
                    //     await userManager.AddToRolesAsync(found, newRoles);
                    // }

                    //await AddLogAsync(found.Id, LogObject.User, LogType.Update, "Cập nhật tài khoản " + found.FullName);

                    if (changed)
                    {
                        //logout người dùng khỏi các thiết bị khác
                        await firebaseService.PushNotificationAsync(new[] { found.Id }, new
                        {
                            Action = "logout",
                            Message = "Tài khoản của bạn vừa được cập nhật, vui lòng đăng nhập lại"
                        });
                    }

                    // if (!string.IsNullOrWhiteSpace(user.Password) && user.Password == user.RePassword)
                    // {
                    //     var token = await userManager.GeneratePasswordResetTokenAsync(found);
                    //     await userManager.ResetPasswordAsync(found, token, user.Password);
                    // }

                    return Ok(await FormatUser(db.Users.Where(item => item.Id == found.Id)).FirstOrDefaultAsync());
                }

                return Error("Đối tượng không tồn tại");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    detail = ex
                });
            }
        }

        [HttpPost("status")]
        public async Task<IActionResult> Status(int id, string username, IdentityStatus status)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                if (!(admin || CurrentUser.UserName == username || id != 1 || id != 2 || !blockedUsers.Contains(username)))
                {
                    return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                }
                //
                var found = await db.Users.FirstOrDefaultAsync(t => t.UserName == username || t.Id == id);
                if (found != null && (status == IdentityStatus.Active || status == IdentityStatus.Blocked))
                {
                    found.Status = status;
                    await db.SaveChangesAsync();
                    return Ok(await FormatUser(db.Users.Where(item => item.Id == found.Id)).FirstOrDefaultAsync());
                }
                return Error(new
                {
                    error = true,
                    message = "Not found or not allow"
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    detail = ex
                });
            }
        }

        [HttpPut("defaultPassword/{id}")]
        //[RsAuthorize(Caps = "User.ResetPassword")]
        public async Task<IActionResult> ChangePasswordDefault(int id, string pwd = "123456")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                if (!admin)
                {
                    return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                }
                var found = await db.Users.FirstOrDefaultAsync(item => item.Id == id);
                if (found != null)
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(found);
                    var result = await userManager.ResetPasswordAsync(found, token, pwd);
                    if (result.Succeeded)
                    {
                        await AddLogAsync(found.Id, LogObject.User, LogType.Update, CurrentUserName + " đổi mật khẩu 1-6 của " + found.UserName);
                        return Success();
                    }
                    return Error("Xảy ra lỗi trong quá trình đổi mật khẩu");
                }
                return Error("Đối tượng không tồn tại");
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

        [HttpPut("reset-password/{id}")]
        //[RsAuthorize(Caps = "User.ResetPassword")]
        public async Task<IActionResult> ResetPassword(int id, [FromBody] UserBody user)
        {
            if (ModelState.IsValid)
            {
                var found = await db.Users.FirstOrDefaultAsync(item => item.Id == user.Id);
                if (found != null)
                {
                    if (!string.IsNullOrWhiteSpace(user.Password) && user.Password == user.RePassword)
                    {
                        var token = await userManager.GeneratePasswordResetTokenAsync(found);
                        var result = await userManager.ResetPasswordAsync(found, token, user.Password);
                        if (result.Succeeded)
                        {
                            //await AddLogAsync(found.Id, LogObject.User, LogType.Update, found.FullName + " đổi mật khẩu");
                            return Success();
                        }
                        return IdentityError(result);
                    }
                    return Error("Mật khẩu không đúng");
                }
                return Error("Đối tượng không tồn tại");
            }
            return ModelError();
        }

        [HttpDelete("{id}")]
        //[RsAuthorize(Caps = "User.Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var found = await db.Users.FindAsync(id);
            if (id == 1 || found.UserName == "admin")
            {
                return Error("Không thể xóa tài khoản admin");
            }

            if (found != null)
            {

                //logout người dùng khỏi các thiết bị khác
                await firebaseService.PushNotificationAsync(new[] { found.Id }, new
                {
                    Action = "logout",
                    Message = "Tài khoản của bạn vừa được cập nhật, vui lòng đăng nhập lại"
                });

                try
                {
                    db.Users.Remove(found);

                    await db.SaveChangesAsync();
                    await AddLogAsync(found.Id, LogObject.User, LogType.Delete, "Xóa tài khoản " + found.FullName);

                    return Success("Xóa thành công");
                }
                catch
                {
                    db.Entry(found).State = EntityState.Unchanged;
                    found.Status = IdentityStatus.Deleted;
                    await db.SaveChangesAsync();

                    return Ok(new
                    {
                        success = true,
                        changeStatus = true,
                        status = IdentityStatus.Deleted,
                        message = "Đã chuyển sang trạng thái xóa"
                    });
                }

            }
            return Error("Đối tượng không tồn tại");
        }

        [HttpPut("change-password")]
        public async Task<IActionResult>
       ChangePassword([FromBody] UserHoangAnhBody user)
        {
            var admin = CurrentUser.Roles.Any(t => t.RoleId == 1) || CurrentUserName == "VNW0014502"|| CurrentUserName == "VNW0012055";
            if (!admin)
            {
                return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
            }

            try
            {
                var found = await db.Users.FirstOrDefaultAsync(item => item.UserName == user.UserName.ToUpper());
                if (found != null)
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(found);
                    var result = await userManager.ResetPasswordAsync(found, token, user.Password);
                    if (result.Succeeded)
                    {
                        return Ok(new
                        {
                            success = true,
                            message = "Thành công",
                            code = found.UserName,
                            fullName = found.FullName,
                            department = found.DepartmentCode
                        });
                    }
                    return IdentityError(result);
                }
                return Error("Object does not exist");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = "Change password is Error",
                    Detail = ex
                });
            }
        }

        [HttpPost("sqlUser")]
        public async Task<IActionResult> QuerySQLUser(string search, string captcha = "")
        {
            try
            {
                if (captcha != string.Format("fHs{0}", DateTime.Now.ToString("MMdd")))
                {
                    return Error("not allow!");
                }
                if (string.IsNullOrWhiteSpace(search))
                {
                    return Ok(new List<ApplicationUser>());
                }
                var data = FormatQuerySQL(string.Format("select TOP 10 UserName, FullName, PhoneNumber, DepartmentCode, DepartmentName from Users where UserName like 'C%' and (UserName like '%{0}%' or FullName like '%{0}%' or DepartmentCode like '%{0}%')", search));
                return Ok(data);
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        /// <summary>
        /// cập nhật thông tin người dùng nhanh (cho web)
        /// </summary>
        /// <param name="search"></param>
        /// <param name="captcha"></param>
        /// <returns></returns>
        [HttpPost("updateQuick")]
        public async Task<IActionResult> UpdateQuick([FromBody] UserBody model)
        {
            try
            {
                if (!(CurrentUserName == "VNW0014502" || CurrentUserName == "VNW0012055"))
                {
                    return Error("Chỉ có Trần Cúc mới có quyền thay đổi");
                }
                var user = await db.Users.FirstOrDefaultAsync(t => t.Id == model.Id);
                var changed = false;
                if (!string.IsNullOrWhiteSpace(model.FullName))
                {
                    changed = true;
                    user.FullName = model.FullName;
                }
                if (!string.IsNullOrWhiteSpace(model.FullNameVi))
                {
                    changed = true;
                    user.FullNameVi = model.FullNameVi;
                }
                if (!string.IsNullOrWhiteSpace(model.DepartmentCode))
                {
                    changed = true;
                    user.DepartmentCode = model.DepartmentCode;
                }
                if (!string.IsNullOrWhiteSpace(model.DepartmentName))
                {
                    changed = true;
                    user.DepartmentName = model.DepartmentName;
                }
                if (changed)
                    await db.SaveChangesAsync();
                return Ok(model);
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        [HttpPost("sqlLogs")]
        public async Task<IActionResult> QuerySQLLogs(string search, string captcha = "")
        {
            try
            {
                if (captcha != string.Format("fHs{0}", DateTime.Now.ToString("MMdd")))
                {
                    return Error("not allow!");
                }
                if (string.IsNullOrWhiteSpace(search))
                {
                    return Ok(new List<Log>());
                }
                var data = FormatQuerySQL(string.Format("select TOP 100 * from ManagerLogs where ObjectCode = '{0}'", search));
                return Ok(data);
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        /// <summary>
        /// lấy số lượng thành viên của các tổ
        /// </summary>
        /// <param name="search"></param>
        /// <param name="captcha"></param>
        /// <returns></returns>
        [HttpGet("countUserDeparts")]
        public async Task<IActionResult> QuantityUserOfDepartment(string search, string captcha = "")
        {
            try
            {
                if (captcha != string.Format("fHs{0}", DateTime.Now.ToString("MMdd")))
                {
                    return Error("not allow!");
                }
                var sql = "SELECT DepartmentCode AS code, COUNT(UserName) AS quantity FROM Users WHERE Status = 1 AND UserName NOT IN ('VNW0001248', 'VNW0005272', 'VNW0000014') AND UserName LIKE 'VNW%' AND DepartmentCode IS NOT NULL GROUP BY DepartmentCode ORDER BY DepartmentCode DESC;";
                if (!string.IsNullOrWhiteSpace(search))
                {
                    sql = string.Format("SELECT DepartmentCode AS code, COUNT(UserName) AS quantity FROM Users WHERE Status=1 AND UserName NOT IN ('VNW0001248', 'VNW0005272', 'VNW0000014') AND UserName LIKE 'VNW%' AND DepartmentCode IS NOT NULL AND DepartmentCode like '%{0}%' GROUP BY DepartmentCode ORDER BY DepartmentCode DESC;", search);
                }
                var data = FormatQuerySQL(sql);
                return Ok(data);
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        [HttpGet]
        [Route("reset-all-passwords")]
        public async Task<IActionResult> ResetAllPasswords()
        {
            try
            {
                var stopwatch = Stopwatch.StartNew(); // 👈 bắt đầu đo thời gian
                var allUsers = await db.Users.Where(t => !t.IsPc && t.UserName.Contains("VNW")).ToListAsync();

                int batchSize = 100; // mỗi batch xử lý 100 người
                int delayMilliseconds = 500; // chờ 1 giây giữa các batch

                int successCount = 0;
                int failCount = 0;
                var failedUsers = new List<object>();

                for (int i = 0; i < allUsers.Count; i += batchSize)
                {
                    var batch = allUsers.Skip(i).Take(batchSize);

                    foreach (var user in batch)
                    {
                        var token = await userManager.GeneratePasswordResetTokenAsync(user);
                        var result = await userManager.ResetPasswordAsync(user, token, "123456");

                        if (result.Succeeded)
                        {
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                            failedUsers.Add(new
                            {
                                user.UserName,
                                Errors = result.Errors.Select(e => e.Description)
                            });
                        }
                    }

                    // chờ giữa các batch
                    if (i + batchSize < allUsers.Count)
                    {
                        await Task.Delay(delayMilliseconds);
                    }
                }

                return Ok(new
                {
                    Message = $"Đã reset mật khẩu cho {successCount} người dùng.",
                    Failures = failedUsers,
                    Sum = allUsers.Count,
                    elapsedMs = stopwatch.ElapsedMilliseconds // 👈 trả thời gian thực thi về cho client
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    detail = ex
                });
            }
        }

    }
}
