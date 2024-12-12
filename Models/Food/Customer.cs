using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Customer
    {
        [Key]
        [MaxLength(10)]
        public string UserName { get; set; }

        [MaxLength(10)]
        public string PhoneCompany { get; set; }

        [MaxLength(12)]
        public string PhoneMobile { get; set; }

        public DateTime JoinDate { get; set; }

        public DateTime ActiveDate { get; set; }

        public Status Status { get; set; }

        /// <summary>
        /// Địa điểm giao món
        /// </summary>
        [MaxLength(4)]
        public string PlaceCode { get; set; }

        [ForeignKey("PlaceCode")]
        public virtual Place Place { get; set; }

        [MaxLength(4)]
        public string PlaceCodeDefault { get; set; } //cài đặt địa điểm nhập vào là mặc định mỗi khi đặt món (hiển thị mặc định)

        // [ForeignKey("PlaceCodeDefault")]
        // public virtual Place PlaceDefault { get; set; }
    }
}