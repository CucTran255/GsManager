using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api
{
    public class GsLicenseAttribute : AuthorizeAttribute
    {
        public GsLicenseAttribute()
        {
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme;
            Policy = "GsLicense";
        }

        public License License { get; set; }
    }
}
