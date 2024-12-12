using GsHoangAnh.Api.Lib;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Primitives; 
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api
{

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class GsRequireAccessKeyAttribute : ActionFilterAttribute, IAllowAnonymous
    {
        private string defaultKey;
        public GsRequireAccessKeyAttribute()
        {
            this.defaultKey = GsEncryption.GetMd5Hash("gs-hoanganh-devlopment");
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.HttpContext.Request.Headers.TryGetValue("AccessKey", out StringValues values))
            {
                if (!values.Any(v => v == defaultKey))
                {
                    context.Result = new UnauthorizedResult();
                }
            }
            else
            {
                context.Result = new UnauthorizedResult();
            }

            base.OnActionExecuting(context);
        }
    }
}
