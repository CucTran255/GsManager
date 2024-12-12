using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace GsHoangAnh.Api.Models {
    public class Log {
        [Key]
        public Int64 Id { get; set; }

        [Display (Name = "Hành động (Thêm,Sửa,Xóa...)")]
        public LogType Action { get; set; }

        [Display (Name = "Nội Dung")]
        public string Content { get; set; }

        [Display (Name = "Đối tượng xử lý")]
        public LogObject Object { get; set; }

        [Required]
        [Display (Name = "ID dối tượng xử lý")]
        public int ObjectId { get; set; }

        [Display (Name = "Code dối tượng xử lý")]
        //[MaxLength(20)]
        public string ObjectCode { get; set; }

        [Display (Name = "Người thực hiện hành động")]
        public int UserId { get; set; }

        [Display (Name = "Là lỗi")]
        public bool IsError { get; set; }

        public DateTime LogTime { get; set; }

        [ForeignKey ("UserId")]
        public virtual ApplicationUser Creator { get; set; }

    }

    [NotMapped]
    public class LogMoveOpportunityContent {
        public string Content { get; set; }

        public int From { get; set; }
    }

    [NotMapped]
    public class LogMonthHistory {
        public int Value { get; set; }
        public int Month { get; set; }
         public int Year { get; set; }
        public string Time {get;set;}
        public List<Log> Logs {get;set;}
    }

}