using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json; 

namespace GsHoangAnh.Api.Services
{
    public class MultiSiteAccessor
    {
        //private Multisite multisite;
        // private SiteConfiguration currentConfig;
        private HostString host;

        private IConfiguration config;

        public MultiSiteAccessor(IHttpContextAccessor contextAccessor,
            IConfiguration config,
            IOptionsSnapshot<AppSettings> appSettingSnapshot)
        {
            this.config = config;
            if (contextAccessor.HttpContext != null)
            {
                this.host = contextAccessor.HttpContext.Request.Host;
                //currentConfig = GetSiteConfiguration(this.host);
            }
        }

        public List<string> Sites
        {
            get
            {
                Regex urlReg = new Regex(@"[-a-zA-Z0-9@:%._\+~#=]{2,256}\.[a-z]{2,6}\b([-a-zA-Z0-9@:%_\+.~#?&//=]*)");
                return config.GetSection("Sites")
                    .GetChildren()
                    .Select(c => c.Key)
                    .Where(v => urlReg.IsMatch(v))
                    .ToList();
            }
        }

        public string GetHostName()
        {
            return host.Host;
        }

        public string GetConnection()
        {
            return GetConnection(host,"");
        }

        public string GetConnection(string svName)
        {
            return GetConnection(host,svName);
        }

        public string GetConnection(HostString host, string svName)
        {
            var cnn = config.GetConnectionStringByHost(host.Host, svName);
            return string.IsNullOrWhiteSpace(cnn) ? config.GetConnectionStringByHost("localhost",svName) : cnn;
        }
        public StringeeConfig GetStringeeConfig(HostString host)
        {
            var conf = config.GetStringeeConfigByHost(host.Host);
            return conf == null ? config.GetStringeeConfigByHost("localhost") : conf;
        }
        public StringeeConfig GetStringeeConfig()
        {
            return GetStringeeConfig(host);
        }
         
        public string GetLicenseKey()
        {
            return GetLicenseKey(host);
        }

        public string GetLicenseKey(HostString host)
        {
            var lc = config.GetLicenseKey(host.Host);
            return string.IsNullOrWhiteSpace(lc) ? config.GetLicenseKey("Default") : lc;
        }

        public string GetStorageFolder()
        {
            return GetStorageFolder(host);
        }

        public string GetStorageFolder(HostString host)
        {
            var folder = config.GetUploadFolder(host.Host);
            if (string.IsNullOrWhiteSpace(folder))
            {
                var def = config.GetUploadFolder("Default");
                return string.IsNullOrWhiteSpace(def) ? "default" : def;
            }
            return folder;
        }
 
    } 
}