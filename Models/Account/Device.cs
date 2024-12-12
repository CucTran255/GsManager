using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Device
    {
        [Display(Name = "ID")]
        public int Id { get; set; }

        [Display(Name = "Người dùng")]
        public int UserId { get; set; }

        [Display(Name = "Token")]
        [MaxLength(300)]
        public string Token { get; set; }

        [Display(Name = "Lần cuối kết nối")]
        public DateTime LastConnection { get; set; }

        [Display(Name = "Loại thiết bị")]
        public DeviceType Type { get; set; }

        [MaxLength(50)]
        [Display(Name = "Model thiết bị")]
        public string Model { get; set; }

        [MaxLength(50)]
        [Display(Name = "Hãng")]
        public string Brand { get; set; }

        [Display(Name = "Ngừng hoạt động")]
        public bool Disabled { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [NotMapped]
        public virtual bool IsExpoToken => this.Token?.Contains("ExponentPushToken") == true;
    }


}
