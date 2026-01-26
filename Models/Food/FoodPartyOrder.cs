using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class FoodPartyOrder
    {
        [Display(Name = "ID")]
        [MaxLength(12)]
        [Key]
        public string Code { get; set; } //0250913-1343 (yyyMMdd-HHmm)

        [MaxLength(10)]
        public string Customer { get; set; }

        [MaxLength(55)]
        public string CustomerName { get; set; }

        public int Quantity { get; set; }

        public int MenuId { get; set; }
        [MaxLength(2)]
        public string GroupCode { get; set; }

        public DateTime PartyDate { get; set; }

        public decimal Total { get; set; }

        public DateTime CreateDate { get; set; }

        [MaxLength(1)]
        public string Status { get; set; } //1-ĐÃ ĐẶT 2-ĐÃ DUYỆT 3-SẴN SÀNG 4-HOÀN TẤT

    }
}