using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    // public class IncidentReport
    // {
    //     [Key]
    //     [MaxLength(2)]
    //     public string Code { get; set; }

    //     /// <summary>
    //     /// 優先權：一般、
    //     /// Quyền ưu tiên
    //     /// </summary>

    //     [MaxLength(200)]
    //     public string Priority{ get; set; }

    //     // /// <summary>
    //     // /// 處理人員：(應用一組、應用二組、系統運轉組、程控一組、程控二組所以人員名單)
    //     // /// Nhân viên xử lý: (Nhóm ứng dụng 1, Nhóm ứng dụng 2, Nhóm vận hành hệ thống, Nhóm điều khiển chương trình 1, Nhóm điều khiển chương trình 2, danh sách tất cả nhân viên)
    //     // /// </summary>
    //     // [MaxLength(200)]
    //     // public string PersonnelHandling { get; set; }

    //     /// <summary>
    //     /// 緊急程度: 一般、緊急
    //     /// Mức độ khẩn cấp: Thông thường, Khẩn cấp
    //     /// </summary>
    //     [MaxLength(200)]
    //     public string UrgencyLevel { get; set; }

    //     /// <summary>
    //     /// 問題分類：操作諮詢、程式問題、資料問題、硬體故障、網路問題、工程維護、其他事項配合
    //     /// Phân loại vấn đề: Tư vấn vận hành, Vấn đề chương trình, Vấn đề dữ liệu, Sự cố phần cứng, Vấn đề mạng, Bảo trì kỹ thuật, Các hạng mục phối hợp khác
    //     /// </summary>
    //     [MaxLength(200)]
    //     public string IssueCate { get; set; }

    //     /// <summary>
    //     /// 影響範圍: A、B、C、D、出貨
    //     /// Phạm vi ảnh hưởng: A, B, C, D, Giao hàng
    //     /// </summary>
    //     [MaxLength(200)]
    //     public string ImpactScope { get; set; }

    //     /// <summary>
    //     /// 問題來源：MMS、EMS、EAI、ARMS、IMES、LIMS、PES、ERP-Ext.、技術中心機房、產銷資訊中心機房、ADSS、火警警報系統、機房空調系統、環控系統、電氣室、UPS室、發電機室、門窗及冷氣、其他
    //     /// Nguồn gốc vấn đề: MMS, EMS, EAI, ARMS, IMES, LIMS, PES, ERP-Ext., Phòng máy trung tâm kỹ thuật, Phòng máy trung tâm thông tin sản xuất và bán hàng, ADSS, Hệ thống báo cháy, Hệ thống điều hòa không khí phòng máy, Hệ thống kiểm soát môi trường, Phòng điện, Phòng UPS, Phòng máy phát điện, Cửa sổ và điều hòa, Khác
    //     /// </summary>

    //     [MaxLength(200)]
    //     public string SourceOfIssue { get; set; }

    //     /// <summary>
    //     /// 處理狀況：未處理、已處理
    //     /// Tình trạng xử lý: Chưa xử lý, Đã xử lý
    //     /// </summary>
    //     [MaxLength(200)]
    //     public string HandlingStatus { get; set; }
        
    // }


    public class IncidentRpCheck
    {
        [Key]
        [MaxLength(18)] //BP-YYY-MM-DD-1404-40-66-T
        public string Code { get; set; }

        /// <summary>
        /// 主旨:
        /// Chủ đề chính, ý chính
        /// </summary>
        [MaxLength(300)]
        public string Subject { get; set; }

        /// <summary>
        /// 處理人員:
        /// Người xử lý
        /// </summary>
        [MaxLength(10)]
        public string Handler { get; set; }

        [MaxLength(20)]
        public string HandlerName { get; set; }

        /// <summary>
        /// 填表日期
        /// Ngày điền biểu mẫu.
        /// </summary>
        public DateTime DateOfForm { get; set; }

        /// <summary>
        /// 發生日期
        /// Ngày xảy ra sự việc.
        /// </summary>
        public DateTime DateOfOccurrence { get; set; }
        /// <summary>
        /// 填單人:
        /// Người điền đơn
        /// </summary>
        [MaxLength(10)]
        public string Creator { get; set; }

        [MaxLength(20)]
        public string CreatorName { get; set; }
        /// <summary>
        /// 聯絡人:
        /// Người liên hệ
        /// </summary>
        [MaxLength(10)]
        public string ContactPerson { get; set; }

        [MaxLength(20)]
        public string ContactPersonName { get; set; }

        /// <summary>
        /// Chủ quản trực tiếp
        /// </summary>
        [MaxLength(10)]
        public string Checker { get; set; }

        [MaxLength(20)]
        public string CheckerName { get; set; }

        /// <summary>
        /// 問題說明:
        /// Mô tả vấn đề:
        /// </summary>
        [MaxLength(500)]
        public string  IssueDes { get; set; }

        /// <summary>
        /// 處理說明:
        /// Hướng dẫn xử lý:
        /// </summary>
        [MaxLength(500)]
        public string  ResolutionDes { get; set; }

        /// <summary>
        /// 處理者:
        /// Người giải quyết, người thực hiện quá trình
        /// </summary>
        [MaxLength(10)]
        public string Processor { get; set; }

        [MaxLength(20)]
        public string ProcessorName { get; set; }
        /// <summary>
        /// 表單序號:
        /// Mã số mẫu:
        /// </summary>
        [MaxLength(20)]
        public string FormSerial { get; set; }

        /// <summary>
        /// 問題分類
        /// Phân loại Vấn đề (Issue Category)
        /// </summary>
        [MaxLength(10)]
        public string IssueCate { get; set; }

        /// <summary>
        /// 影響範圍
        /// Phạm vi ảnh hưởng
        /// </summary>
        [MaxLength(10)]
        public string ImpactScope { get; set; }
        /// <summary>
        /// 緊急程度
        /// khẩn cấp
        /// </summary>
        [MaxLength(5)]
        public string UrgencyLevel { get; set; }

        /// <summary>
        /// 分機:
        /// Số máy bàn Công ty
        /// </summary>
        [MaxLength(10)]
        public string Extension { get; set; }

        /// <summary>
        /// 處理狀況：未處理、已處理
        /// Tình trạng xử lý: Chưa xử lý, Đã xử lý
        /// </summary>
        [MaxLength(10)]
        public string HandlingStatus { get; set; }

        /// <summary>
        /// 問題來源:
        /// Nguồn gốc vấn đề hoặc nguyên nhân gây ra sự cố.
        /// </summary>
        [MaxLength(15)]
        public string SourceOfIssue { get; set; }

        /// <summary>
        /// 作業結束時間:
        /// Nguồn gốc vấn đề hoặc nguyên nhân gây ra sự cố.
        /// </summary>
        public DateTime?  DateComplete { get; set; }

         /// <summary>
        /// 單位:
        /// Đơn vị
        /// </summary>
        [MaxLength(4)]
        public string DepartCode { get; set; }

        [MaxLength(100)]
        public string DepartName { get; set; }

        public DateTime CreateDate { get; set; }

        public IncidentStatus Status { get; set; }

        [MaxLength(300)]
        public string Images { get; set; }
        
    }

}