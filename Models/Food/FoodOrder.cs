using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class FoodOrder
    {
        //SG-240529082501
        [Key]
        [MaxLength(18)]
        public string Code { get; set; }

        [MaxLength(10)]
        public string UserName { get; set; }

        [MaxLength(50)]
        public string FullName { get; set; }

        [MaxLength(10)]
        public string DepartCode { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime CreateDate { get; set; }

        public MealType MealType { get; set; }

        public ActionType ActionType { get; set; }

        //tổng tiền của đơn hàng
        public decimal Total { get; set; }

        public StatusOrder Status { get; set; }

        public virtual ICollection<FoodOrderDetail> Details { get; set; }

        public virtual ICollection<FoodLog> Logs { get; set; }

        /// <summary>
        /// Địa điểm giao món
        /// </summary>
        [MaxLength(4)]
        public string PlaceCode { get; set; }    

        [ForeignKey("PlaceCode")]
        public virtual Place Place { get; set; }
        /// <summary>
        /// Nhà cung cấp
        /// </summary>
        [MaxLength(4)]
        public string SupplierCode { get; set; }        

        [ForeignKey("SupplierCode")]
        public virtual FoodSupplier FoodSupplier { get; set; }

        //thời gian dùng bữa
        [MaxLength(5)]
        public string DiningTime { get; set; }

        /// <summary>
        /// Tên bàn: B01, B22,...
        /// /// 20241218
        /// </summary>
        [MaxLength(3)]
        public string TableCode { get; set; }
    }
    public class FoodOrderDetail
    {
        [Key]
        public int Id { get; set; }
        public int FoodId { get; set; }

        [Required] 
        [MaxLength(18)]
        public string OrderCode { get; set; }

        public decimal Quantity { get; set; }

        //hộp, cái
        [MaxLength(20)]
        public string Unit { get; set; }

        public decimal Price { get; set; }

        [ForeignKey("FoodId")]
        public virtual Food Food { get; set; }

        [ForeignKey("OrderCode")]
        public virtual FoodOrder FoodOrder { get; set; }
    }

    public class FoodLog
    {
        [Key]
        [MaxLength(20)]
        public string Code { get; set; }

        [MaxLength(18)]
        public string FoodOrderCode { get; set; }

        [MaxLength(10)]
        public string UserNameManager { get; set; }

        [MaxLength(10)]
        public string UserNameFood { get; set; }

        public string Content { get; set; }

        public DateTime CreateDate { get; set; }

        [ForeignKey("FoodOrderCode")]
        public virtual FoodOrder FoodOrder { get; set; }

        public int? UserId { get; set; }

        public LogType LogType { get; set; }
    }

}
