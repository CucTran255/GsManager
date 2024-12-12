using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    //nhiều dòng row có ngày giống nhau (mỗi row là 1 món, bởi vì mỗi ngày có thể giá khác nhau)
    public class FoodDay
    {
        [Key]
        [MaxLength(15)]
        public string Code { get; set; }

        public DateTime FoodDate { get; set; }

        public MealType MealType { get; set; }
        
        //Phân loại thực đơn (món trong xưởng, món cho 9 tầng)
        public FoodDayType FoodDayType {get;set;}

        public int FoodId { get; set; }
        public decimal Quantity { get; set; }
        public decimal QuantityOrder { get; set; }
        //hộp, cái
        [MaxLength(20)]
        public string Unit { get; set; }

        public decimal Price { get; set; }

        [ForeignKey("FoodId")]
        public virtual Food Food { get; set; }

        /// <summary>
        /// Nhà cung cấp
        /// </summary>
        [MaxLength(4)]
        public string SupplierCode { get; set; }

        [ForeignKey("SupplierCode")]
        public virtual FoodSupplier FoodSupplier { get; set; }

    }

    

}
