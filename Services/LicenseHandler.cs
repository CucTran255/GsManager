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
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace GsHoangAnh.Api.Services
{
    public class GsLicenseRequirement : IAuthorizationRequirement
    {

    }

    public class GsLicenseHandler : AuthorizationHandler<GsLicenseRequirement>
    {
        LicenseService licenseService;
        License currentLicense;

        public GsLicenseHandler(LicenseService licenseService)
        {
            this.licenseService = licenseService;
            currentLicense = licenseService.CurrentLicense.License;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, GsLicenseRequirement requirement)
        {
            var mvcContext = context.Resource as Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext;

            if (mvcContext != null && context.User.Identity.IsAuthenticated)
            {
                var actionDescriptor = mvcContext.ActionDescriptor as Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor;

                if (actionDescriptor != null)
                {
                    var attributes = GetCustomAttributes(actionDescriptor.ControllerTypeInfo);
                    var methodAttributes = actionDescriptor.MethodInfo.CustomAttributes.Where(at => at.AttributeType == typeof(GsAuthorizeAttribute));

                    attributes.AddRange(methodAttributes);

                    var listLicenses = attributes.SelectMany(at =>
                            at.NamedArguments.Where(na =>
                                na.MemberName == "License" &&
                                na.TypedValue.ArgumentType.Name == "License" &&
                                na.TypedValue.Value != null
                            ).Select(na => (License)na.TypedValue.Value)
                        ).ToList();

                    foreach (var license in listLicenses)
                    {
                        // // nếu license hiện tại không thuộc dãy điều kiện
                        // if ((currentLicense & license) != license)
                        // {
                        //     return Task.CompletedTask;
                        // }

                        if (license > currentLicense)
                        {
                            return Task.CompletedTask;
                        }
                    }

                    context.Succeed(requirement);
                }
            }

            return Task.CompletedTask;
        }

        private List<CustomAttributeData> GetCustomAttributes(TypeInfo typeInfo)
        {
            var type = typeof(GsLicenseAttribute);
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
