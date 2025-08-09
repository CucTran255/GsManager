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
    public class NotifyNoteIncidentBody
    {
        public string UserName { get; set; }
        public string Manager { get; set; }
        public string ManagerSenior { get; set; }
    }


    public class HttpV2Body
    {
        public string title { get; set; }
        public string body { get; set; }
        public string badge { get; set; }
    }
}