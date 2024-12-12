using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Web;
using Newtonsoft.Json; 
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Hosting;
using Flurl;
using Flurl.Http;
using GsHoangAnh.Api.Lib;

namespace GsHoangAnh.Api.Services
{
    public class LicenseService
    {
        LicenseInfo currentLicense = null;
        LicenseConfig config = new LicenseConfig();

        string homeUrl;
        bool isDeveloper;

        private IMemoryCache cache;

        public LicenseService(
            IHttpContextAccessor httpContextAccessor, IMemoryCache cache,
            IConfiguration appconfig, MultiSiteAccessor multisiteAccessor, IHostingEnvironment env)
        {
           // this.homeUrl = httpContextAccessor.HttpContext.Request.GetHomeUrl();
            config.ServiceUrl = appconfig.GetExternalServiceUrl("License");
            config.LicenseKey = multisiteAccessor.GetLicenseKey();

            this.isDeveloper = env.IsDevelopment();
            this.cache = cache;

            currentLicense = GetLicense();
        }

        public LicenseInfo GetLicense()
        {
            if (!string.IsNullOrWhiteSpace(config.LicenseKey))
            {
                if (cache.TryGetValue<LicenseInfo>(config.LicenseKey, out LicenseInfo info))
                {
                    if (info.EndDate > DateTime.Now)
                    {
                        return info;
                    }
                }

                var key = config.LicenseKey;
                var url = config.ServiceUrl ?? "http://license.ecrm.vn";
                var code = "404";

                try
                {
                    code = url
                        .AppendPathSegment("check")
                        .AppendPathSegment(key)
                        .WithHeader("origin", homeUrl)
                        .GetStringAsync().Result.Trim();

                    if (code == "400" || code == "401" || code == "404")
                    {
                        return new LicenseInfo();
                    }
                    else
                    {
                        var json_string = GsEncryption.FromBase64(code);
                        info = JsonConvert.DeserializeObject<LicenseInfo>(json_string);

                        var cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSlidingExpiration(TimeSpan.FromHours(4));

                        cache.Set(config.LicenseKey, info, cacheEntryOptions);

                        return info;
                    }
                }
                catch
                {
                    if (this.isDeveloper) throw;
                }
            }

            return new LicenseInfo();
        }

        public void ResetLicense()
        {
            cache.Remove(config.LicenseKey);
            currentLicense = GetLicense();
        }

        public LicenseInfo CurrentLicense
        {
            get
            {
                return currentLicense;
            }
        }

        public LicenseConfig Config
        {
            get
            {
                return this.config;
            }
        }
    }
}