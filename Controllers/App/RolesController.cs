using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/roles")]
    public class RolesController : BaseController
    {
        LicenseService licenseService;
        License currentLicense;
        private readonly RoleManager<Role> roleManager;

        public RolesController(RoleManager<Role> roleManager, LicenseService licenseService)
        {
            this.roleManager = roleManager;
            this.licenseService = licenseService;
            currentLicense = licenseService.CurrentLicense.License;
        }

        [HttpGet] //lấy danh sách roles từ roleId số 3 trở đi, ẩn 2 role đầu
        public async Task<IActionResult> GetList()
        {
            try
            {
                var useRoles = options.GetOption<string>("useRoles", "");
                var admin = User.IsInRole("Administrators") || CurrentUserId == 4 || useRoles.Contains(CurrentUser.UserName);
                var query = db.Roles.OrderBy(item => item.ParentId).AsNoTracking();
                if (!admin)
                {
                    query = query.Where(t => t.Id >= 3);
                }
                var list = await FormatRole(query).ToListAsync();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return Error("You can't get list!");
            }
        }

        [ResponseCache(Duration = 30)]
        [HttpGet("capabilities")]
        public IActionResult GetCaps()
        {
            return Ok(GetAllCaps(currentLicense));
        }

        [NonAction]
        public static IEnumerable<string> GetAllCaps(License currentLicense)
        {
            Assembly asm = Assembly.GetAssembly(typeof(GsHoangAnh.Api.Program));

            var list = asm.GetTypes()
                    .Where(type => typeof(GsHoangAnh.Api.BaseController).IsAssignableFrom(type))
                    .Where(type =>
                            type.GetCustomAttributes<GsLicenseAttribute>().Any() == false ||
                            type.GetCustomAttributes<GsLicenseAttribute>().Any(l => l.License <= currentLicense)
                        )
                    .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public))
                    .Where(method =>
                            method.GetCustomAttributes<GsLicenseAttribute>().Any() == false ||
                            method.GetCustomAttributes<GsLicenseAttribute>().Any(l => l.License <= currentLicense)
                        )
                    .OrderBy(x => x.DeclaringType.Name).ThenBy(x => x.Name)
                    .SelectMany(x => x.GetCustomAttributes<GsAuthorizeAttribute>().Select(a => a.Caps))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .SelectMany(x => x.Split(new char[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries))
                    .Select(x => x.Trim());

            var list2 = asm.GetTypes()
                    .Where(type => typeof(GsHoangAnh.Api.BaseController).IsAssignableFrom(type))
                    .Where(type =>
                            type.GetCustomAttributes<GsLicenseAttribute>().Any() == false ||
                            type.GetCustomAttributes<GsLicenseAttribute>().Any(l => l.License <= currentLicense)
                        )
                    .SelectMany(x => x.GetCustomAttributes<GsAuthorizeAttribute>().Select(a => a.Caps))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .SelectMany(x => x.Split(new char[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries))
                    .Select(x => x.Trim());

            list = list.Concat(list2).Distinct()
                .OrderBy(item =>
                    item.Contains("Manage") ? 1 :
                    item.Contains("Create") ? 2 :
                    item.Contains("Edit") ? 3 :
                    item.Contains("Delete") ? 4 : 5)
                .ToList();

            return list;
        }

        [HttpPut("{id}/capabilities")]
        [GsAuthorize()]
        public async Task<IActionResult> UpdateCaps(int id, [FromBody] string[] caps)
        {
            var claimns = await db.RoleClaims.Where(rc => rc.RoleId == id).ToListAsync();
            caps = caps ?? new string[0];

            var oldCaps = claimns.Select(cl => cl.ClaimValue).ToList();
            var removeCaps = oldCaps.Where(c => !caps.Contains(c)).ToList();
            var newCaps = caps.Where(c => !oldCaps.Contains(c)).ToList();

            var removeClaims = claimns.Where(item => removeCaps.Contains(item.ClaimValue)).ToList();

            removeClaims.ForEach(item => db.RoleClaims.Remove(item));

            newCaps.ForEach(cap =>
            {
                db.RoleClaims.Add(new IdentityRoleClaim<int>
                {
                    RoleId = id,
                    ClaimType = "GsCap",
                    ClaimValue = cap
                });
            });

            await db.SaveChangesAsync();

            if (removeCaps.Any() || newCaps.Any())
            {
                var uids = await db.Users.Where(u => u.Roles.Any(r => r.RoleId == id)).Select(u => u.Id).ToListAsync();

                // await firebaseService.PushNotificationAsync(uids, new
                // {
                //     Action = "logout",
                //     Message = "Quyền truy cập ứng dụng của bạn đã thay đổi, vui lòng đăng nhập lại"
                // });
            }

            return Success();
        }


        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RoleBody role)
        {
            var useRoles = options.GetOption<string>("useRoles", "");
            var admin = User.IsInRole("Administrators") || CurrentUserId == 4 || useRoles.Contains(CurrentUser.UserName);
            if (!admin)
            {
                return Error("Bạn không có quyền thay đổi (not authorize! - just admin department)");
            }
            if (ModelState.IsValid)
            {
                var newRole = new Role
                {
                    Name = role.PositionName,
                    ParentId = role.ParentId,
                    PositionName = role.PositionName,
                    Description = role.Description,
                    DepartmentId = role.DepartmentId,
                    Status = IdentityStatus.Active
                };

                if (role.DepartmentId > 0)
                {
                    newRole.Name = string.Format("{0}-{1}", role.DepartmentId, role.PositionName.Sanitize());
                }

                if (db.Roles.Any(r => r.Name == newRole.Name))
                {
                    return Error("Chức vụ này đã tồn tại");
                }

                var result = await roleManager.CreateAsync(newRole);

                if (result.Succeeded)
                {
                    await AddLogAsync(newRole.Id, LogObject.Roles, LogType.Create, "Thêm quyền " + newRole.Name);
                    return Ok(await FormatRole(db.Roles.Where(r => r.Id == newRole.Id)).FirstOrDefaultAsync());
                }

                return IdentityError(result);
            }
            return ModelError();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] RoleBody role)
        {
            var useRoles = options.GetOption<string>("useRoles", "");
            var admin = User.IsInRole("Administrators") || CurrentUserId == 4 || useRoles.Contains(CurrentUser.UserName);
            if (!admin)
            {
                return Error("Bạn không có quyền thay đổi (not authorize! - just admin department)");
            }
            if (ModelState.IsValid)
            {
                var found = await roleManager.Roles.Where(item => item.Id == id).FirstOrDefaultAsync();

                if (role.DepartmentId > 0)
                {
                    found.Name = string.Format("{0}-{1}", role.DepartmentId, role.PositionName.Sanitize());
                }
                else
                {
                    found.Name = role.PositionName;
                }

                if (db.Roles.Any(r => r.Name == found.Name && r.Id != found.Id))
                {
                    return Error("Chức vụ này đã tồn tại");
                }

                found.ParentId = role.ParentId;
                found.PositionName = role.PositionName;
                found.Description = role.Description;
                found.Status = role.Status;
                found.DepartmentId = role.DepartmentId;

                var createResult = await roleManager.UpdateAsync(found);

                var result = await roleManager.UpdateAsync(found);

                if (result.Succeeded)
                {
                    await AddLogAsync(found.Id, LogObject.Roles, LogType.Update, "Cập nhật quyền " + found.Name);
                    return Ok(await FormatRole(db.Roles.Where(r => r.Id == found.Id)).FirstOrDefaultAsync());
                }

                return IdentityError(result);
            }

            return ModelError();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (db.Users.Any(item => item.Roles.Any(r => r.RoleId == id)))
            {
                return Error("Không thể xóa, quyền này đã được gán cho người dùng");
            }

            var found = await db.Roles.FindAsync(id);
            if (found != null)
            {
                db.Roles.Remove(found);
                await db.SaveChangesAsync();
                await AddLogAsync(found.Id, LogObject.Roles, LogType.Delete, "Xóa quyền " + found.Name);
                return Success();
            }

            return Error("Đối tượng không tồn tại");
        }

        //RoleId =1,2 được phép cấp quyền từ roleId số 3 trở đi
        [HttpPost]
        [Route("setRole")]
        public async Task<IActionResult> UserUpdateRole(int userId, int roleId)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
                var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
                var adminUserAllows = new List<int> { 3, 4, 5, 6, 7 };
                if (admin || (adminUser && adminUserAllows.Contains(roleId) && userId > 7))
                {
                    var user = db.Users.FirstOrDefault(t => t.Id == userId);
                    var role = db.Roles.FirstOrDefault(t => t.Id == roleId);
                    if (user != null)
                    {
                        await userManager.AddToRoleAsync(user, role.Name);
                        return Success(string.Format("{0} đã được cấp quyền {1}", user.UserName, role.Name));
                    }
                }
                else
                {
                    return Error(new { error = "Error", message = "Bạn không được phép cấp một số quyền quá cao, cũng như một số người bạn không được phép cấp (Not Authorize)" });
                }
            }
            catch (Exception ex)
            {
                return Error(new { error = "Error", message = "Update role is error! " + ex.Message });
            }
            return Error(new { error = "Error", message = "Update role is error!. + userId=" + userId });
        }

        [HttpPost]
        [Route("updateUserRole")]
        public async Task<IActionResult> UsernameUpdateRole(string username, int roleId = 11)
        {
            try
            {
                var admin = User.IsInRole("Administrators") || CurrentUserId == 4 || User.IsInRole("1-bo-phan-an-toan")
                || User.IsInRole("1-admindepartments") || User.IsInRole("1-admin_user_management")
                || CurrentUserId == 9;
                var user = db.Users.FirstOrDefault(t => t.UserName == username.Trim().ToUpper());

                if (admin && roleId >= 10 && user != null && user.Id > 2)
                {

                    var role = db.Roles.FirstOrDefault(t => t.Id == roleId);
                    if (user != null)
                    {
                        await userManager.AddToRoleAsync(user, role.Name);
                        return Json(new { success = true, user = user.UserName, FullName = user.FullName, userId = user.Id, role = role.Name });
                    }
                }
                else
                {
                    return Error(new { error = "Error", message = "Bạn không được phép cấp một số quyền quá cao (Not Authorize)" });
                }
            }
            catch (Exception ex)
            {
                return Error(new { error = "Error", message = "Update role is error! " + ex.Message });
            }
            return Error(new { error = "Error", message = "Update role is error!. + username=" + username });
        }

        [HttpDelete]
        [Route("removeRole")]
        public async Task<IActionResult> UserDeleteRole(int userId, int roleId)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
                var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
                var adminUserAllows = new List<int> { 3, 4, 5, 6, 7 };
                if (admin || (adminUser && adminUserAllows.Contains(roleId) && userId > 7))
                {
                    var user = db.Users.FirstOrDefault(t => t.Id == userId);
                    var role = db.Roles.FirstOrDefault(t => t.Id == roleId);
                    if (user != null)
                    {
                        await userManager.RemoveFromRoleAsync(user, role.Name);
                        return Json(new { success = true, Message = "Delete role of use", user = user, role = role });
                    }
                }
                else
                {
                    return Json(new { error = "Error", message = "Bạn không được phép delete một số quyền quá cao (Not Authorize)" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = "Error", message = "Delete role is error! " + ex.Message });
            }
            return Json(new { error = "Error", message = "Delete role is error!. + userId=" + userId });
        }

    }
}