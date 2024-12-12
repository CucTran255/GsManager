using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models {
    public class Attachment {
        [Display (Name = "ID")]
        public int Id { get; set; }

        [MaxLength (300)]
        [Display (Name = "Tên")]
        public string Title { get; set; }

        [MaxLength (300)]
        [Display (Name = "Url")]
        public string Url { get; set; }

        [MaxLength (355)]
        [Display (Name = "Url root")]
        public string UrlRoot { get; set; }

        [MaxLength (300)]
        [Display (Name = "Hình đại diện")]
        public string Thumbnail { get; set; }

        [MaxLength (10)]
        [Display (Name = "Phần mở rộng")]
        public string Extension { get; set; }

        [Display (Name = "Kích thước")]
        public long Size { get; set; }

        [MaxLength (200)]
        [Display (Name = "Kiểu")]
        public string Type { get; set; }

        [Display (Name = "Ngày tạo")]
        public DateTime CreateDate { get; set; }
    }
}