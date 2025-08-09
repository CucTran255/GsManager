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
    public class MgVehicleIncidentBody
    {
        public string Code { get; set; }
        public string Description { get; set; }

        [MaxLength(300)]
        public string ImageUrl { get; set; }
        public string Flag { get; set; }

    }

    public class MgVehicleIncidentFlagBody
    {
        public int Id { get; set; }
        public string Flag { get; set; }
    }

}