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
    public class FoodPartyBody
    {
        public FoodPartyBody()
        {
            Path = "foods/party";
            CreateThumbnail = false;
            InsertDb = false;
        }

        public IFormFile File { get; set; }
        public string Path { get; set; }
        public bool Overwrite { get; set; }
        public bool CreateThumbnail { get; set; }
        public bool InsertDb { get; set; }
        public string ChangeNameTo { get; set; }
        public int? ImageWidth { get; set; }
        public int? ImageHeight { get; set; }
        //
        public string NameVi { get; set; }

        public string NameTw { get; set; }

        public string Image { get; set; }

        public string GroupCode { get; set; }

        public int SortOrder { get; set; }
        public int FoodPartyId { get; set; }
    }


}
