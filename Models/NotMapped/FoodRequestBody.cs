using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;

namespace GsHoangAnh.Api.RequestBody
{
    // User model
    public class FoodBody
    {
        public FoodBody()
        {
            Path = "foods/foods";
            CreateThumbnail = false;
            InsertDb = false;
        }

        public IFormFile File { get; set; }
        public string Path { get; set; }
        public bool Overwrite { get; set; }
        public bool CreateThumbnail { get; set; }
        public bool InsertDb { get; set; }
        public string ChangeNameTo { get; set; }
        public int? ImageWidth { get; set; }
        public int? ImageHeight { get; set; }
        //
        public string NameVi { get; set; }

        public string NameTw { get; set; }

        public string Unit { get; set; }
        public decimal Quantity { get; set; }

        public decimal Price { get; set; }

        public string Image { get; set; }

        public string Description { get; set; }

        public Status Status { get; set; }

        public string SupplierCode { get; set; } //Nha cung cap
    }


    public class FoodOrderBody
    {
        public string Code { get; set; }

        public string UserName { get; set; }

        public DateTime? Birthday { get; set; }

        public string DepartmentCode { get; set; }

        public string DepartmentName { get; set; }

        public string PlaceCode { get; set; }

        public ActionType ActionType { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime CreateDate { get; set; }

        //tổng tiền của đơn hàng
        public decimal Total { get; set; }

        public StatusOrder Status { get; set; }
        public List<FoodOrderDetailBody> Details { get; set; }

        public string DiningTimes { get; set; } //thời gian mặc định của cả Sáng, Trưa, Tối (do khách hàng chọn)

        public FoodDayType FoodDayType { get; set; } //trong xuong ỏ 9 tang

        public string SupplierCode { get; set; } //Nha cung cap

        public string TableCode { get; set; }
    }

    //Group theo MealType
    public class FoodOrderDetailBody
    {
        public int FoodId { get; set; }

        public string OrderCode { get; set; }

        public decimal Quantity { get; set; }

        public string Unit { get; set; }

        public decimal Price { get; set; }

        public MealType MealType { get; set; }
    }

    public class FoodOrderGroupByBody
    {
        public MealType MealType { get; set; }
        public List<FoodOrderDetailBody> Details { get; set; }
    }

    public class FoodUpdateStatusRequest
    {
        public string[] Codes { get; set; }
        public StatusOrder Status { get; set; }
    }

    public class BodyFoodDayExcel
    {
        public DateTime FoodDate { get; set; }
        public int MealType { get; set; }
        public int FoodId { get; set; }
        public string FoodNameVi { get; set; }
        public string FoodNameTw { get; set; }
        public string Unit { get; set; }

        public string PlaceCode { get; set; }
        public string PlaceNameVi { get; set; }
        public string PlaceNameTw { get; set; }

        public decimal StockQuantity { get; set; }
        public decimal StockQuantityOrder { get; set; }
        public decimal InventoryQuantity { get; set; }

        public decimal QuantityHere { get; set; }
        public decimal QuantityOut { get; set; }
        public decimal TotalQuantity { get; set; }
        public string SupplierCode { get; set; }
    }

    public class BodyERPCustomer
    {

        public string FullName { get; set; }

        public string UserName { get; set; }
        public int CardChanged { get; set; }
        public string CardNo { get; set; }
    }

    public class BodyFoodOrderUserExcel
    {
        public DateTime OrderDate { get; set; }
        public string DiningTime { get; set; }

        public string CardNo { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }

        public decimal Total { get; set; }
    }

    public class BodyFoodOrderUserByPlaceExcel
    {
        public DateTime OrderDate { get; set; }
        public string DiningTime { get; set; }

        public string CardNo { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }

        public decimal Total { get; set; }

        public string PlaceCode { get; set; }
        public string PlaceNameVi { get; set; }
        public string PlaceNameTw { get; set; }
    }

    public class BodyUserCustomer
    {
        public string UserName { get; set; }

        public string PlaceCode { get; set; }
        public string PlaceCodeDefault { get; set; }

        public string PhoneCompany { get; set; }

        public string PhoneMobile { get; set; }

        public DateTime? JoinDate { get; set; }

        public DateTime? ActiveDate { get; set; }

        public byte? Status { get; set; }

        //User

        public string CardNo { get; set; }

        public int? CardChanged { get; set; }

        public string FullName { get; set; }
        public string FullNameVi { get; set; }

        public string DepartmentCode { get; set; }

        public string DepartmentName { get; set; }

        public string CompanyCode { get; set; }

    }

    public class BodyYourUser
    {
        public string UserName { get; set; }
        public int Id { get; set; }
        public string CardNo { get; set; }

        public int? CardChanged { get; set; }

        public string FullName { get; set; }
        public string FullNameVi { get; set; }

        public string DepartmentCode { get; set; }

        public string DepartmentName { get; set; }

        public string CompanyCode { get; set; }
        public string Type { get; set; }
    }

    public class FoodOrderPdfBody
    {
        // Thông tin chung của đơn hàng
        public string Code { get; set; }
        public string UserName { get; set; }
        public DateTime OrderDate { get; set; }
        public int MealType { get; set; }
        public byte ActionType { get; set; }
        public decimal Total { get; set; }
        public string DiningTime { get; set; }

        // Tên đầy đủ (viết theo ngôn ngữ khác nhau)
        public string FullNameTw { get; set; } // Tên đầy đủ tiếng Trung
        public string FullName { get; set; }   // Tên đầy đủ tiếng Việt hoặc lấy từ FoodOrder

        // Thông tin liên hệ khách hàng
        public string PhoneCompany { get; set; }
        public string PhoneMobile { get; set; }

        // Chi tiết đơn hàng (gộp nhiều chi tiết thành chuỗi)
        public string FoodIds { get; set; }    // Mã ID món ăn
        public string OrderCodes { get; set; } // Mã đơn hàng
        public string Quantities { get; set; } // Số lượng
        public string Units { get; set; }      // Đơn vị
        public string Prices { get; set; }     // Giá tiền từng món

        // Tên món ăn (theo ngôn ngữ)
        public string FoodNamesVi { get; set; } // Tên món ăn tiếng Việt
        public string FoodNamesTw { get; set; } // Tên món ăn tiếng Trung
        public string FoodPrices { get; set; }  // Giá món ăn

        // Thông tin địa điểm
        public string PlaceCode { get; set; }   // Mã địa điểm
        public string PlaceNameVi { get; set; } // Tên địa điểm tiếng Việt
        public string PlaceNameTw { get; set; } // Tên địa điểm tiếng Trung

        public string SupplierCode { get; set; }
    }

    public class FoodOrderReportSumFHSBody
    {
        public DateTime OrderDate { get; set; }
        public byte MealType { get; set; }
        public decimal Quantity { get; set; }
        public decimal TotalMoney { get; set; }
    }

    public class FoodOrderTemByPlace
    {
        public string PlaceCode { get; set; }
        public string PlaceNameVi { get; set; }
        public string PlaceNameTw { get; set; }
        public string FoodAndQuantity { get; set; }
        public string FoodViAndQuantity { get; set; }
        public string FoodTwAndQuantity { get; set; }
    }

    public class TopFoodOfOrderDateBody
    {
        public string NameVi { get; set; }
        public string NameTw { get; set; }
        public decimal Price { get; set; }
        public decimal TotalQuantity { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class FoodOrderListMobile
    {
        public string Code { get; set; }
        public string UserName { get; set; }
        public string FullNameVi { get; set; }
        public string FullName { get; set; }
        public string DepartCode { get; set; }
        public DateTime? OrderDate { get; set; }
        public DateTime? CreateDate { get; set; }
        public byte MealType { get; set; }
        public byte ActionType { get; set; }
        public decimal TotalMoney { get; set; }
        public byte Status { get; set; }
        public string PlaceCode { get; set; }
        public string SupplierCode { get; set; }
        public string DiningTime { get; set; }
        public string TableCode { get; set; }
        public string NameVis { get; set; }
        public string NameTws { get; set; }

        public decimal CountDetail { get; set; }
        public string DetailProductVi { get; set; }
        public string DetailProductTw { get; set; }
    }
}
