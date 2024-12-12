using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GsHoangAnh.Api.Models
{
    public class FoodSupplier
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }
        [MaxLength(300)]
        public string NameVi { get; set; }
        [MaxLength(100)]
        public string NameTw { get; set; }
        public bool IsDefault { get; set; }
        public int Order { get; set; }
        public virtual ICollection<FoodOrder> Orders { get; set; }
        public virtual ICollection<Food> Foods { get; set; }
    }

}
