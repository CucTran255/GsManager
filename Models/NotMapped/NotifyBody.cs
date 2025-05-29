 using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;

namespace GsHoangAnh.Api.RequestBody
{
    public class NotifyDto
        {
            public string Body { get; set; }
            public string UserName { get; set; }
        }
        public class NotifyRetryContext
        {
            public NotifyDto Notify { get; set; }
            public List<Device> Devices { get; set; }
            public int RetryCount { get; set; } = 0;
        }
}