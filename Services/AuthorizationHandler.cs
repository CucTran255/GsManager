using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IO;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
//using GsHoangAnh.Api.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using GsHoangAnh.Api.Lib;
using Microsoft.Extensions.Primitives;

namespace GsHoangAnh.Api
{
    public class GsCapAuthorizationRequirement : IAuthorizationRequirement
    {

    }

    public class GsCapAuthorizationHandler : AuthorizationHandler<GsCapAuthorizationRequirement>
    {
        ApplicationDbContext dbContext;
        public GsCapAuthorizationHandler(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, GsCapAuthorizationRequirement requirement)
        {
            if (context.Resource == null)
            {
                if (context.User.Identity.IsAuthenticated)
                {
                    context.Succeed(requirement);
                }
            }
            else
            {
                var mvcContext = context.Resource as Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext;

                if (mvcContext != null && context.User.Identity.IsAuthenticated)
                {
                    var securityStamp = context.User.Claims
                       .Where(c => c.Type == "AspNet.Identity.SecurityStamp")
                       .Select(c => c.Value).FirstOrDefault();
                    var username = context.User.Identity.Name;
                    var ok = dbContext.Users.Any(user =>
                        user.UserName == username &&
                        user.Status == IdentityStatus.Active &&
                        user.SecurityStamp == securityStamp &&
                        user.LockoutEnd == null);

                    if (!ok)
                    {
                        return Task.CompletedTask;
                    }

                    if (context.User.IsInRole("Administrators"))
                    {
                        context.Succeed(requirement);
                    }
                    else
                    {
                        var actionDescriptor = mvcContext.ActionDescriptor as Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor;

                        if (actionDescriptor != null)
                        {
                            var attributes = GetCustomAttributes(actionDescriptor.ControllerTypeInfo);
                            var methodAttributes = actionDescriptor.MethodInfo.CustomAttributes.Where(at => at.AttributeType == typeof(GsAuthorizeAttribute));

                            attributes.AddRange(methodAttributes);

                            string capPrefix = "Branch0.";

                            if (mvcContext.HttpContext.Request.Headers.TryGetValue("BranchId", out var branchId))
                            {
                                capPrefix = "Branch" + branchId + ".";
                            }
                            else if (mvcContext.HttpContext.Request.Query.TryGetValue("BranchId", out var branchId2))
                            {
                                capPrefix = "Branch" + branchId2 + ".";
                            }

                            var caps = attributes.SelectMany(at =>
                                    at.NamedArguments.Where(na =>
                                        na.MemberName == "Caps" && na.TypedValue.Value != null
                                    ).SelectMany(na =>
                                        na.TypedValue.Value.ToString().Split(new[] { ',', '|', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                    )
                                ).Select(c => capPrefix + c).ToList();

                            if (caps.Any())
                            {
                                var any = dbContext.Users.Any(u =>
                                    u.UserName == context.User.Identity.Name &&
                                    u.Roles.Any(r => r.Role.Claims.Any(
                                       cl => cl.ClaimType == "GsCap" &&
                                       caps.Contains(cl.ClaimValue)
                                   ))
                                );

                                if (!any)
                                {
                                    return Task.CompletedTask;
                                }
                            }

                            context.Succeed(requirement);
                        }
                    }
                }
            }

            return Task.CompletedTask;
        }

        private List<CustomAttributeData> GetCustomAttributes(TypeInfo typeInfo)
        {
            var type = typeof(GsAuthorizeAttribute);
            List<CustomAttributeData> list = new List<CustomAttributeData>();
            if (typeInfo.Namespace.Contains("GsHoangAnh"))
            {
                list = typeInfo.CustomAttributes.Where(at => at.AttributeType == type).ToList();
                list.AddRange(GetCustomAttributes(typeInfo.BaseType.GetTypeInfo()));
            }
            return list;
        }
    }
}
