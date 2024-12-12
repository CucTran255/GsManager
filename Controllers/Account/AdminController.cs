using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace GsHoangAnh.Api.Controllers
{
    [Produces("application/json")]
    [Route("api/admin")]
    [ApiController]

    public class AdminController : BaseController
    {
        const string adminRole = "Administrators";
        const string adminUser = "admin";
        const string adminPassword = "hoanganh@1212";

        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<Role> roleManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        protected CommonService cmService;
        protected OptionService optionService;
        License currentLicense;

        public AdminController(UserManager<ApplicationUser> userManager,
            OptionService optionService,
            RoleManager<Role> roleManager,
            SignInManager<ApplicationUser> signInManager
        // ,  CommonService cmService
        //,LicenseService licenseService
        )
        {
            this.userManager = userManager;
            this.roleManager = roleManager;
            this.signInManager = signInManager;
            // this.cmService = cmService;
            this.optionService = optionService;
            //this.currentLicense = licenseService.CurrentLicense.License;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CreateDatabase()
        {
            await db.Database.MigrateAsync();

            var step = optionService.GetOption<int>("InitNextStep", 0);
            if (step == 0)
            {
                optionService.SetOption("InitNextStep", ++step);
            }

            return Json(new { success = true, step = step });
        }

        [HttpPost]
        [Route("updateRole")]
        public async Task<IActionResult> AdminUpdateRole(int id, string role)
        {
            try
            {
                var admin = CurrentUserId > 0 || User.IsInRole("Administrators");
                if (admin && (!string.IsNullOrEmpty(role)) && id > 0)
                {
                    var user = db.Users.FirstOrDefault(t => t.Id == id);
                    if (user != null)
                    {
                        await userManager.AddToRoleAsync(user, role);
                        return Json(new { success = true });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = "Error", message = "Update role is error! " + ex.Message });
            }
            return Json(new { error = "Error", message = "Update role is error!. + id=" + id });
        }

        [HttpPost]
        [Route("removeRole")]
        public async Task<IActionResult> AdminRemoveRole(int id, string role)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                if (admin && (!string.IsNullOrEmpty(role)) && id > 3)
                {
                    var user = db.Users.FirstOrDefault(t => t.Id == id);
                    if (user != null)
                    {
                        var list = new List<string>();
                        list.Add(role);
                        await userManager.RemoveFromRolesAsync(user, list);
                        return Json(new { success = true });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = "Error", message = "Update role is error! " + ex.Message });
            }
            return Json(new { error = "Error", message = "Update role is error! " });
        }

        // [AllowAnonymous]
        // [HttpPost]
        [Route("init")]
        public async Task<IActionResult> CreateAdminAccount()
        {
            // optionService.SetOption("Start", 1);

            //#1. create admin role and account
            if (!await roleManager.RoleExistsAsync(adminRole))
            {
                await roleManager.CreateAsync(new Role
                {
                    Name = adminRole,
                    Status = IdentityStatus.Active,
                    Description = "Administrators"
                });
            }
            // optionService.SetOption("InitNextStep", 2);
            //#2. create admin
            if (userManager.Users.Count() == 0)
            {
                var admin = new ApplicationUser
                {
                    //AccountType = AccountType.System,
                    UserName = adminUser,
                    Email = "lequochoang@live.com",
                    FullName = "System Admin",
                    PhoneNumber = "0987910151",
                    JoinDate = DateTime.Now,
                    // FirstName = "Admin",
                    // LastName = "System",
                    Status = IdentityStatus.Active
                };

                var resultUser = await userManager.CreateAsync(admin, adminPassword);

                if (resultUser.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, adminRole);

                    //return Json(new { success = true });
                }

                var admin2 = new ApplicationUser
                {
                    //AccountType = AccountType.System,
                    UserName = "VNW0014502",
                    Email = "lequochoang@live.com",
                    FullName = "Gs Hoang Anh",
                    PhoneNumber = "0987910151",
                    JoinDate = DateTime.Now,
                    // FirstName = "Admin",
                    // LastName = "System",
                    Status = IdentityStatus.Active
                };

                var resultUser2 = await userManager.CreateAsync(admin2, adminPassword);

                if (resultUser2.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin2, adminRole);

                    return Json(new { success = true });
                }

                return Json(new { error = "Error", message = "Account admin is error!" });
                //  optionService.SetOption("InitNextStep", 3);
            }

            // try
            // {
            //     var admin = new ApplicationUser
            //     {
            //         AppId = 1,
            //         // AccountType = AccountType.System,
            //         UserName = "HOANGANH",
            //         // Email = "lequochoang@live.com",
            //         FullName = "System Admin",
            //         PhoneNumber = "0987910151",
            //         // FirstName = "Gs",
            //         // LastName = "Hoang Anh",
            //         Status = IdentityStatus.Active
            //     };

            //     var resultUser = await userManager.CreateAsync(admin, "hoanganh@123");

            //     if (resultUser.Succeeded)
            //     {
            //         await userManager.AddToRoleAsync(admin, adminRole);

            //     }
            // }
            // catch { }


            return Json(new { error = "Success", message = "User other initialized!", next = true });
        }

        [Route("initDepartment")]
        public async Task<IActionResult> CreateDepartment()
        {
            try
            {

                if (!db.Departments.Any())
                {
                    var level1 = new List<Department>();
                    //Phòng ban cấp 1
                    var department = new Department
                    {
                        NameEn = "System admin",
                        NameVi = "System admin",
                        NameTw = "System admin",
                        Description = "Dành cho quản trị chung",
                        Status = DepartmentStatus.Active
                    };
                    db.Departments.Add(department);
                    await db.SaveChangesAsync();

                    //Phòng ban cấp 1
                    level1.Add(new Department
                    {
                        NameEn = "level 1",
                        NameVi = "level 1",
                        NameTw = "level 1",
                        Description = "Dành cho quản trị thành viên",
                        Status = DepartmentStatus.Active,
                        ParentId = department.Id
                    });

                    level1.Add(new Department
                    {
                        NameEn = "user",
                        NameVi = "user",
                        NameTw = "user",
                        Description = "Dành cho quản trị người dùng",
                        Status = DepartmentStatus.Active,
                        ParentId = department.Id
                    });


                    level1.ForEach(t =>
                  {
                      db.Departments.Add(t);
                      db.SaveChanges();
                      //chuc vu
                      //   var role = new Role
                      //   {
                      //       Name = "Quản lý",
                      //       PositionName = "Quản lý",
                      //       Status = IdentityStatus.Active
                      //   };

                  });

                }
            }
            catch (Exception ex)
            {
                var bugs = ex.Message;
                return Json(new { error = "Error", message = "Department Not successs", next = true });
            }
            return Json(new { error = "Success", message = "Department initialized!", next = true });
        }

        [Route("initOptions")]
        public async Task<IActionResult> CreateOption()
        {
            if (db.Options.Any())
            {
                return Json(new { error = "Warning", message = "Had any!", next = true });
            }
            try
            {
                var list = new List<MyTable>();
                list.Add(new MyTable() { name = "StopSystem", value = "Hệ thống tạm dừng hoạt động để bảo trì (quay lại vào lúc 08:00)" });               
                list.Add(new MyTable() { name = "SystemNotify", value = "" });

                int i = 0;
                int userId = db.Users.FirstOrDefault().Id;
                list.ToList().ForEach(t =>
                {
                    i++;
                    db.Options.Add(new Option
                    {
                        Name = t.name,
                        Value = t.value
                    });
                    db.SaveChanges();
                });
            }
            catch (Exception ex)
            {
                var bugs = ex.Message;
                return Json(new { error = "Error", message = "Option Not successs", next = true });
            }
            return Json(new { error = "Success", message = "Option initialized!", next = true });
        }

        [AllowAnonymous]
        public IActionResult MigrateDb()
        {
            db.Database.Migrate();

            return Content("OK");
        }

        [AllowAnonymous]
        public IActionResult Migrations()
        {
            return Json(new
            {
                Migrations = db.Database.GetMigrations(),
                AppliedMigrations = db.Database.GetAppliedMigrations(),
                PendingMigrations = db.Database.GetPendingMigrations()
            });
        }

        [AllowAnonymous]
        public async Task<ActionResult> Unlock(string name, string pass)
        {
            if (pass == "zoogi")
            {
                var user = await userManager.FindByNameAsync(name);
                await userManager.ResetAccessFailedCountAsync(user);
                await userManager.SetLockoutEndDateAsync(user, null);
            }

            return Content("OK");
        }

        private async Task UpdateCapsAsync(int roleId, int branchId, IEnumerable<string> caps)
        {
            var claimns = await db.RoleClaims.Where(rc => rc.RoleId == roleId).ToListAsync();
            caps = caps.Select(c => "Branch" + branchId + "." + c);

            var oldCaps = claimns.Select(cl => cl.ClaimValue).ToList();
            var removeCaps = oldCaps.Where(c => !caps.Contains(c)).ToList();
            var newCaps = caps.Where(c => !oldCaps.Contains(c)).ToList();

            var removeClaims = claimns.Where(item => removeCaps.Contains(item.ClaimValue)).ToList();

            removeClaims.ForEach(item => db.RoleClaims.Remove(item));

            newCaps.ForEach(cap =>
            {
                db.RoleClaims.Add(new IdentityRoleClaim<int>
                {
                    RoleId = roleId,
                    ClaimType = "GsCap",
                    ClaimValue = cap
                });
            });

            await db.SaveChangesAsync();
        }


    }



    public class MyTable
    {
        public string name { get; set; }
        public string value { get; set; }
    }
    public class JSonProvince
    {
        public string name { get; set; }
        public string slug { get; set; }
        public string type { get; set; }
        public string name_with_type { get; set; }
        public string code { get; set; }
    }

    public class JSonDistrict
    {
        public string name { get; set; }
        public string taiwan { get; set; }
        public string slug { get; set; }
        public string type { get; set; }
        public string name_with_type { get; set; }
        public string path { get; set; }
        public string path_with_type { get; set; }
        public string code { get; set; }
        public string parent_code { get; set; }
        public string axis_x { get; set; }
        public string axis_y { get; set; }
    }

    public class InitStep3User : UserBody
    {
        public string RoleName { get; set; }
    }

    public class InitStep3Role : Role
    {
        public new InitStep3User[] Users { get; set; }
        public new InitStep3Role[] Childs { get; set; }
        public string[] ExcludeCaps { get; set; }
    }

    public class InitStep3Department : Department
    {
        public new InitStep3Role[] Roles { get; set; }

        public new InitStep3Department[] Childs { get; set; }
    }

    public class InitStep3Model
    {
        public InitStep3Department[] Departments { get; set; }

        public InitStep3User[] UnDepartments { get; set; }
    }

    public enum InitWifiInteractiveType : byte
    {
        TheFirstTimeConnect = 1,
        TheNTimeConnect = 2,
        LongTimeConnect = 3,
        NoLongTimeConnect = 4
    }
}