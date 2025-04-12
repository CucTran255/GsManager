using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class HrCard
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(10)]
        public string UserName { get; set; }

        [MaxLength(50)]
        public string FullName { get; set; }

        [MaxLength(2)]
        public string CompanyCode { get; set; }

        [MaxLength(4)]
        public string DepartmentCode { get; set; }

        [MaxLength(50)]
        public string DepartmentName { get; set; }

        [MaxLength(6)]
        public string CardNumber { get; set; } //mã thẻ tạm
        
        public DateTime CardStartDate { get; set; } //Thời gian mượn thẻ

        public DateTime CardEndDate { get; set; } //Thời gian trả thẻ

        public DateTime CreateDate { get; set; } //ngay cua he thong

        [MaxLength(10)]
        public string Creator { get; set; } //người tạo (người phát thẻ)

        [MaxLength(20)]
        public string CreatorName { get; set; }

        public ReasonCard ReasonCard  { get; set; }

        [MaxLength(10)]
        public string Updater { get; set; } = null!;//người cập nhật (nhận trả thẻ)

        [MaxLength(20)]
        public string UpdaterName { get; set; } = null!;

        [MaxLength(50)]
        public string Description { get; set; } = null!;//mô tả khác

        public StatusCard StatusCard { get; set; }

        [MaxLength(10)]
        public string PhoneNumber {get;set;}

        [MaxLength(10)]
        public string HrSeen {get;set;} //nhân sự xác nhận đã xem thông tin hay chưa
    }
}