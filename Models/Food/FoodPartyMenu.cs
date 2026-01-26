using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class FoodPartyMenu
    {
        [Display(Name = "ID")]
        public int Id { get; set; }

        public int FoodPartyId { get; set; }
        
        [MaxLength(255)]
        public string NameVi { get; set; }

        [MaxLength(100)]
        public string NameTw { get; set; }
        
        [MaxLength(255)]
        public string Image { get; set; }

        [MaxLength(5)]
        public string GroupCode { get; set; }

        public int SortOrder { get; set; } //thứ tự món

        [MaxLength(1)]
        public string Status { get; set; }

        [ForeignKey("FoodPartyId")]
        public virtual FoodParty FoodParty { get; set; }

    }
}