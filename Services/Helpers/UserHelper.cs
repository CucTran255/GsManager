using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api.Services.Helpers
{
    public class UserHelper
    {
        ApplicationDbContext db;

        public UserHelper(ApplicationDbContext db)
        {
            this.db = db;
        }

        public string GetFullCapName(string cap)
        {
            return string.Format("{0}", cap);
        }

        public bool UserHasCap(int userId, string cap)
        {
            return db.Users.Any(u =>
                u.Id == userId &&
                u.Roles.Any(r => r.Role.Claims.Any(
                    cl => cl.ClaimType == "GsCap" && cl.ClaimValue == cap
                ))
            );
        }

        public bool UserHasCap(int userId, int branchId, string cap)
        {
            cap = GetFullCapName(cap);

            return UserHasCap(userId, cap);
        }

        public async Task<bool> UserHasCapAsync(int userId, string cap)
        {
            return await db.Users.AnyAsync(u =>
                u.Id == userId &&
                u.Roles.Any(r => r.Role.Claims.Any(
                    cl => cl.ClaimType == "GsCap" && cl.ClaimValue == cap
                ))
            );
        }

        public async Task<List<int>> GetInferiorIds(int userId)
        {
            var roleIds = await db.Roles
                .Where(r => r.Users.Any(u => u.UserId == userId))
                .Select(item => item.Id).Distinct().ToListAsync();

            roleIds = await GetChildRoleIds(roleIds);

            return await db.Users.Where(u =>
               u.Status == IdentityStatus.Active &&
               u.Roles.Any(r => roleIds.Contains(r.RoleId)) &&
               u.Id != userId
            ).Select(u => u.Id).Distinct().ToListAsync();
        }
        public async Task<List<int>> GetSuperiorIds(int userId)
        {
            var roleIds = await db.Roles
                .Where(r => r.Users.Any(u => u.UserId == userId))
                .Select(item => item.Id).Distinct().ToListAsync();

            roleIds = await GetParentRoleIds(roleIds);

            return await db.Users.Where(u =>
               u.Status == IdentityStatus.Active &&
               u.Roles.Any(r => roleIds.Contains(r.RoleId)) &&
               u.Id != userId
            ).Select(u => u.Id).Distinct().ToListAsync();
        }

        public async Task<List<int>> GetChildRoleIds(List<int> roleIds)
        {
            var childRoles = new List<int>();

            if (roleIds == null || roleIds.Count == 0) return childRoles;

            var childRoles1 = await db.Roles.Where(p => roleIds.Contains(p.Id)).SelectMany(p => p.Childs).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();
            var childRoles2 = await db.Roles.Where(p => roleIds.Contains(p.Id)).SelectMany(p => p.Department.Childs).Distinct().SelectMany(d => d.Roles).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();

            childRoles = childRoles1.Concat(childRoles2).ToList();

            var childRoles3 = await db.Users.Where(u => u.Roles.Any(up => childRoles.Contains(up.RoleId)))
                .SelectMany(u => u.Roles.SelectMany(p => p.Role.Department.Childs)).Distinct()
                .SelectMany(d => d.Roles).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();

            childRoles.AddRange(childRoles3);

            childRoles = childRoles.Distinct().ToList();

            childRoles.AddRange(await GetChildRoleIds(childRoles));

            return childRoles;
        }

        public async Task<List<int>> GetParentRoleIds(List<int> roleIds)
        {
            var parentRoles = new List<int>();

            if (roleIds == null || roleIds.Count == 0) return parentRoles;

            var parentRoles1 = await db.Roles.Where(p => roleIds.Contains(p.Id)).Select(p => p.Parent).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();
            var parentRoles2 = await db.Roles.Where(p => roleIds.Contains(p.Id)).Select(p => p.Department.Parent).Distinct().SelectMany(d => d.Roles).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();

            parentRoles = parentRoles1.Concat(parentRoles2).ToList();

            var parentRoles3 = await db.Users.Where(u => u.Roles.Any(up => parentRoles.Contains(up.RoleId)))
                .SelectMany(u => u.Roles.Select(p => p.Role.Department.Parent)).Distinct()
                .SelectMany(d => d.Roles).Where(p => !roleIds.Contains(p.Id)).Select(p => p.Id).Distinct().ToListAsync();

            parentRoles.AddRange(parentRoles3);

            parentRoles = parentRoles.Distinct().ToList();

            parentRoles.AddRange(await GetParentRoleIds(parentRoles));

            return parentRoles;
        }

    }
}