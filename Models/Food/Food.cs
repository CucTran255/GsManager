using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Food
    {
        [Display(Name = "ID")]
        public int Id { get; set; }


        [MaxLength(300)]
        public string NameVi { get; set; }

        [MaxLength(50)]
        public string NameTw { get; set; }

        //hộp, cái
        [MaxLength(20)]
        public string Unit { get; set; }

        public decimal Quantity { get; set; }

        public decimal Price { get; set; }

        [MaxLength(300)]
        public string Image { get; set; }

        [MaxLength(300)]
        public string Description { get; set; }

        public Status Status { get; set; }

        /// <summary>
        /// Nhà cung cấp
        /// </summary>
        [MaxLength(4)]
        public string SupplierCode { get; set; }

        [ForeignKey("SupplierCode")]
        public virtual FoodSupplier FoodSupplier { get; set; }
    }
    public class Place
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }


        [MaxLength(300)]
        public string NameVi { get; set; }

        [MaxLength(50)]
        public string NameTw { get; set; }


        [MaxLength(300)]
        public string Description { get; set; }

        public Status Status { get; set; }

        public bool IsDefault { get; set; } //xác định nhà khách (hiển thị mặc định)

        public virtual ICollection<FoodOrder> Orders { get; set; }
        public virtual ICollection<Customer> Customers { get; set; }
    }

    public class FoodSync
    {
        public DateTime LogTime { get; set; }

        [MaxLength(20)]
        public string CardNo { get; set; }

        [MaxLength(20)]
        public string PsnName { get; set; }

        [MaxLength(20)]
        public string CtrlNo { get; set; }

        [MaxLength(20)]
        public string CtrlName { get; set; }

        [MaxLength(7)]
        public string Other { get; set; }

        public DateTime DateCreated { get; set; }

        [MaxLength(1)]
        public string Flag { get; set; }

        public DateTime TransferTime { get; set; }

        [MaxLength(10)]
        public string UserName { get; set; }
    }


}
