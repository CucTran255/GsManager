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
    // User model
    public class YourUserBody
    {
        public int Id { get; set; }
        public string UserName { get; set; }

        public string UserNameUpdate { get; set; }

        public string UserNameRemove { get; set; }
        public bool? IsDirect { get; set; }
    }
}