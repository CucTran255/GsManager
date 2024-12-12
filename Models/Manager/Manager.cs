using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class UserFormosa
    {
        [Key]
        [MaxLength(10)]
        public string UserName { get; set; }

        [MaxLength(4)]
        public string DepartmentCode { get; set; } //mã bp, không phải mã tổ.

        [MaxLength(50)]
        public string Duty { get; set; }

        [MaxLength(10)]
        public string Supervisor { get; set; } //chủ quản trực tiếp
        [MaxLength(10)]
        public string SupervisorName { get; set; }

        [MaxLength(10)]
        public string SignerSenior { get; set; } //chủ quản cấp 2

        [MaxLength(10)]
        public string SignerSeniorName { get; set; }
    }

    public class DepartFormosa //ma cac bp trong cty
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }

        [MaxLength(115)]
        public string NameVi { get; set; }

        [MaxLength(100)]
        public string NameTw { get; set; }

        [MaxLength(100)]
        public string Description { get; set; }

        [MaxLength(21)]
        public string ManagerSeniors { get; set; } //các trưởng phòng: VNW;VNW

        [MaxLength(55)]
        public string Managers { get; set; } //các phó phòng
    }
    
    public class ManagerSend //gửi bưu kiện ra ngoài. code = ngày + giờ + phút + giây: 0231226-110756
    {
        [Key]
        [MaxLength(15)]
        public string Code { get; set; }
        [MaxLength(10)]
        public string Creator { get; set; } //người tạo đơn
        [MaxLength(10)]
        public string CreatorName { get; set; }

        [MaxLength(10)]
        public string Supervisor { get; set; } //chủ quản trực tiếp
        [MaxLength(10)]
        public string SupervisorName { get; set; }

        [MaxLength(10)]
        public string SignerSenior { get; set; } //chủ quản cấp 2

        [MaxLength(10)]
        public string SignerSeniorName { get; set; }

        [MaxLength(4)]
        public string DepartShipping { get; set; }

        [MaxLength(4)]
        public string DepartCostBearing { get; set; }

        [MaxLength(20)]
        public string ParcelCode { get; set; }

        [MaxLength(150)]
        public string Recipient { get; set; } //người nhận (Công ty or tên cá nhân)

        [MaxLength(20)]
        public string RecipientPhone { get; set; }

        [MaxLength(255)]
        public string RecipientAddress { get; set; }

        public ParcelType ParcelType { get; set; }

        public DateTime DateSend { get; set; }
        //public DateTime DateUpdate { get; set; }

        public ManagerStatus Status { get; set; }
        public DateTime CreateDate { get; set; }

        //nhà thầu
        [MaxLength(10)]
        public string Outsider { get; set; } //nha thau (nguoi phu trach)
        [MaxLength(55)]
        public string OutsiderName { get; set; }
        public DateTime OutShippingDate { get; set; } //thời gian nhà thầu gửi văn kiện
        public Decimal ParcelWeight { get; set; } //trọng lượng gam
        public Decimal ParcelCost { get; set; } //chi phí vnd
        [MaxLength(150)]
        public string Note { get; set; }

        public virtual ICollection<ManagerLog> Logs { get; set; }
    }
    public class ManagerReceive //nhận bưu kiện ngoài vào. code = mã bộ phận + ngày + giờ + phút: A7-0231226-1107
    {
        [Key]
        [MaxLength(15)]
        public string Code { get; set; }

        [MaxLength(10)]
        public string Creator { get; set; } //người tạo đơn

        [MaxLength(30)]
        public string CreatorName { get; set; }

        [MaxLength(150)]
        public string ExpressCompany { get; set; }

        [MaxLength(20)]
        public string ParcelCode { get; set; }

        public DateTime OutReceiptDate { get; set; } //thời gian nhà thầu tạo đơn

        public ExpressType ExpressType { get; set; }

        [MaxLength(150)]
        public string Sender { get; set; }

        [MaxLength(255)]
        public string SenderAddress { get; set; }

        [MaxLength(4)]
        public string DepartReceiving { get; set; }

        [MaxLength(150)]
        public string RecipientsOnParcel { get; set; }

        public ExpressStatus Status { get; set; }

        [MaxLength(150)]
        public string Note { get; set; }

        public DateTime CreateDate { get; set; }

        [MaxLength(10)]
        public string Receiver { get; set; }

        [MaxLength(10)]
        public string ReceiverName { get; set; }

        public DateTime ReceiverDate { get; set; } //Thời gian nhận văn kiện

        public bool IsPrivate { get; set; } //là riêng tư hay công khai (Chỉ người Người nhận thấy or cả bp thấy đơn này)
    }
    public class ManagerInternal //nhận bưu kiện nội bộ. code = mã bộ phận + ngày + giờ + phút: A7-0231226-1107
    {
        [Key]
        [MaxLength(15)]
        public string Code { get; set; }

        [MaxLength(10)]
        public string Creator { get; set; } //người tạo đơn
        [MaxLength(10)]
        public string CreatorName { get; set; }

        [MaxLength(4)]
        public string DepartmentCode { get; set; }

        [MaxLength(115)]
        public string DepartmentNameVi { get; set; }
        [MaxLength(100)]
        public string DepartmentNameTw { get; set; }
        public DateTime DateConfirmed { get; set; } //ngày nhận văn kiện

        [MaxLength(100)]
        public string Note { get; set; }

        public DateTime CreateDate { get; set; }
    }

    public class ManagerLog {
        [Key]
        public Int64 Id { get; set; }

        public int Status { get; set; }

        [Display (Name = "Nội Dung")]
        [MaxLength(255)]
        public string Content { get; set; }
        
        [Required]

        [Display (Name = "Code dối tượng xử lý")]
        [MaxLength(15)]
        public string ObjectCode { get; set; }

        [Display (Name = "Người thực hiện hành động")]
        [MaxLength(10)]
        public string UserName { get; set; }

        public DateTime LogTime { get; set; }
        

        [ForeignKey("ObjectCode")]
        public virtual ManagerSend ManagerSend { get; set; }

    }
}