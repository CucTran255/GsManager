using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class FoodParty
    {
        [Display(Name = "ID")]
        public int Id { get; set; }

        [MaxLength(255)]
        public string NameVi { get; set; }
        
        [MaxLength(100)]
        public string NameTw { get; set; }

        public decimal Price { get; set; }

        [MaxLength(255)]
        public string Description { get; set; }

        [MaxLength(50)]
        public string GroupCode { get; set; } //cách nhau bởi dấu ; (vd: 1;2;3 -> có 3 thực đơn với 3 code là 1;2;3)

        [MaxLength(1)]
        public string Status { get; set; }

        public virtual ICollection<FoodPartyMenu> Menus { get; set; } //nhớ group theo GroupCode

    }
}