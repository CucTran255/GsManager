using System;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api.RequestBody
{
    public class AttachBody
    {
        public int Id { get; set; }
        public bool IsSolution { get; set; }
        public int Order { get; set; }
        public string Title { get; set; }

        public string Url { get; set; }

        public string UrlRoot { get; set; }

        public string Thumbnail { get; set; }

        public string Extension { get; set; }

        public long Size { get; set; }

        public string Type { get; set; }

        public DateTime CreateDate { get; set; }

    }

}