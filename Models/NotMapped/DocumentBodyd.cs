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
    public class DocumentBody
    {
        public DocumentBody()
        {
            Path = "foods";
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
        public string Code { get; set; } //yyyy-mm-dd hh:mm:ss

        public string Name { get; set; } //de thi hk 1 truong thpt ha huy tap

        public string Link { get; set; }

        public int UserId { get; set; } //chủ sở hữu

        public string Year { get; set; } //năm xuất bản tài liệu này

        public string SubjectCode { get; set; } //math10
        public string DocType { get; set; } //hk1;hk2;..
        public string Province { get; set; } //math10

        public DateTime CreateDate { get; set; } //Thời gian đăng tài liệu

        public string Likes { get; set; } //2;15;... id users

        public string Reports { get; set; } //2;15;... id users
        public string Stores { get; set; } //2;15;... id users (Những người lưu tài liệu này)
        public string UserAnonymity { get; set; }
        public string Book { get; set; } //sgk nếu có
        public Status Status { get; set; }
    }


    public class DocumentImageBody
    {
        public int Id { get; set; }
         public DocumentImageBody()
        {
            Path = "foods";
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
    }

}