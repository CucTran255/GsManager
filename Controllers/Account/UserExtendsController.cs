//danh cho các chức năng muốn sử dụng dữ liệu của Users.
//author: gshoanganh-20241016
using System;
using System.Collections.Generic;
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
    [Route("api/userExtends")]
    public class UserExtendsController : BaseController
    {
        //IncidentReport
        /// <summary>
        /// Lấy ra danh sách đồng nghiệp cùng bộ phận
        /// </summary>
        /// <param name="page"></param>
        /// <param name="pagesize"></param>
        /// <param name="search"></param>
        /// <param name="stickyIds"></param>
        /// <param name="excluded"></param>
        /// <param name="status"></param>
        /// <param name="departCode"></param>
        /// <returns></returns>
        [HttpGet("userYourDeparts")]
        public async Task<IActionResult> GetListYourDepartment(
                    int page = 1, int pagesize = 20, string search = "",
                    int[] stickyIds = null, int[] excluded = null, IdentityStatus? status = null,
                    string departCode = "")
        {
            // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1) || CurrentUserName == "VNW0014502";
            // var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
            // if (!(admin || adminUser))
            // {
            //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
            // }
            var currentDepart = CurrentUser.DepartmentCode;
            var query = db.Users
                .Include(c => c.Roles)
                .ThenInclude(c => c.Role.Department)
                .Where(t => (t.UserName.Substring(0, 3) == "VNW" || t.UserName.Substring(0, 1) == "C")
                && t.DepartmentCode.Substring(0, 1) == currentDepart.Substring(0, 1))
                .AsNoTracking();
            var total = await query.CountAsync();
            //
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
            //
            //query = query.OrderByDescending(item => item.UserName);
            //query.OrderBy(item => item.Id);
            query = query.OrderByDescending(t => t.DepartmentCode == currentDepart) // Ưu tiên users có DepartmentCode trùng với currentDepart
                        .ThenBy(t => t.UserName); // Các tiêu chí sắp xếp khác (nếu cần)

            query = query.Skip((page - 1) * pagesize).Take(pagesize);

            var list = await FormatUserSmallInfo(query).ToListAsync();

            if (page > 1 && list.Count == 0)
            {
                return await GetListYourDepartment(page - 1, pagesize, search, stickyIds, excluded, status);
            }

            if (stickyIds != null && page == 1)
            {
                var query2 = db.Users.AsNoTracking().Where(item => stickyIds.Contains(item.Id));
                var list2 = await FormatUserSmallInfo(query2).ToListAsync();
                list.AddRange(list2);
            }

            return Ok(new
            {
                total = total,
                items = list
            });
        }

        //IncidentReport
        /// <summary>
        /// Lấy ra danh sách đồng nghiệp cùng tổ
        /// </summary>
        [HttpGet("userYourGroups")]
        public async Task<IActionResult> GetListYourGroup(
                    int page = 1, int pagesize = 20, string search = "",
                    int[] stickyIds = null, int[] excluded = null, IdentityStatus? status = null,
                    string departCode = "")
        {
            // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1) || CurrentUserName == "VNW0014502";
            // var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2);
            // if (!(admin || adminUser))
            // {
            //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
            // }
            var currentDepart = CurrentUser.DepartmentCode;
            var query = db.Users
                .Include(c => c.Roles)
                .ThenInclude(c => c.Role.Department)
                .Where(t => (t.UserName.Substring(0, 3) == "VNW" || t.UserName.Substring(0, 1) == "C")
                && t.DepartmentCode.Substring(0, 3) == currentDepart.Substring(0, 3))
                .AsNoTracking();
            var total = await query.CountAsync();
            //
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
            //
            //query = query.OrderByDescending(item => item.UserName);
            query = query.OrderByDescending(t => t.DepartmentCode == currentDepart) // Ưu tiên users có DepartmentCode trùng với currentDepart
                        .ThenBy(t => t.UserName); // Các tiêu chí sắp xếp khác (nếu cần)
            //query.OrderBy(item => item.Id);

            query = query.Skip((page - 1) * pagesize).Take(pagesize);

            var list = await FormatUserSmallInfo(query).ToListAsync();

            if (page > 1 && list.Count == 0)
            {
                return await GetListYourDepartment(page - 1, pagesize, search, stickyIds, excluded, status);
            }

            if (stickyIds != null && page == 1)
            {
                var query2 = db.Users.AsNoTracking().Where(item => stickyIds.Contains(item.Id));
                var list2 = await FormatUserSmallInfo(query2).ToListAsync();
                list.AddRange(list2);
            }

            return Ok(new
            {
                total = total,
                items = list
            });
        }
    }
}