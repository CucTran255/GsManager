using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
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
    public class SyntaxHelper
    {
        ApplicationDbContext db;
        OptionService options;

        public SyntaxHelper(ApplicationDbContext db, OptionService options)
        {
            this.db = db;
            this.options = options;
        } 

        public string ReplaceForEmail(string content, ApplicationUser user)
        {
            //todo
            return content;
        }

        private string Replace(string content, string pattern, string value)
        {
            return Regex.Replace(content, pattern, value ?? "");
        }

        private string Replace(string content, string pattern, string value, RegexOptions options)
        {
            return Regex.Replace(content, pattern, value ?? "", options);
        }
    }
}