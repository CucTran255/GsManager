using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api
{
    public class GsAuthorizeAttribute : AuthorizeAttribute
    {
        public GsAuthorizeAttribute()
        {
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme;
            Policy = "GsCheckCap";
        }

        public string Caps { get; set; }
    }
}
