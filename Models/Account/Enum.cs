using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{

    [GsEnum]
    public enum Gender : byte
    {
        [Display(Name = "Chưa biết")]
        Unknow = 0,

        [Display(Name = "Nam")]
        Male = 1,

        [Display(Name = "Nữ")]
        Female = 2,

        [Display(Name = "Khác")]
        Other = 3
    }

    [GsEnum]
    public enum IdentityStatus : byte
    {
        [Display(Name = "Hoạt động")]
        Active = 1,

        [Display(Name = "Không hoạt động")]
        Inactive = 2,

        [Display(Name = "Đã xóa")]
        Deleted = 3,

        [Display(Name = "Đã khóa")]
        Blocked = 4,

        [Display(Name = "Chưa xác nhận")]
        UnConfirmed = 5
    }

    public enum NotificationType : byte
    {
        /// <summary>
        /// Thông báo công việc
        /// </summary>
        Normal = 0,

        /// <summary>
        /// Thông báo hệ thống
        /// </summary>
        System = 1,

        /// <summary>
        /// Thông báo khác
        /// </summary>
        Orther = 2,

        /// <summary>
        /// Chỉ dành cho admin
        /// </summary>
        AdminOnly = 3,
    }

    public enum NotificationStatus : byte
    {
        /// <summary>
        /// Mới tạo
        /// </summary>
        New = 0,

        /// <summary>
        /// Đã xem 
        /// </summary>
        Viewed = 1,

        /// <summary>
        /// Đã đọc
        /// </summary>
        Clicked = 2,

        /// <summary>
        /// /// Đã đóng
        /// </summary>
        Closed = 3
    }

    [GsEnum]
    public enum DepartmentStatus : byte
    {
        [Display(Name = "Hoạt động")]
        Active = 1,

        [Display(Name = "Không hoạt động")]
        Inactive = 2,
    }

    [GsEnum]
    public enum LogObject : byte
    {

        [Display(Name = "Người dùng")]
        User = 1,

        [Display(Name = "Tài khoản")]
        Account = 2,

        [Display(Name = "Vai trò")]
        Roles = 3,
        [Display(Name = "Đặt món")]
        FoodOrder = 11,

        [Display(Name = "Gửi bưu kiện")]
        ManagerSend = 21,

        [Display(Name = "Nhận bưu kiện")]
        ManagerReceive = 22,

        [Display(Name = "Message")]
        Message = 22,

        [Display(Name = "Ghi chú")]
        Note = 241,

        [Display(Name = "Tất cả")]
        All = 255,

    }

    [GsEnum]
    public enum LogType : byte
    {
        [Display(Name = "Tất cả")]
        All = 98,

        [Display(Name = "Không xác định")]
        Any = 99,

        [Display(Name = "Thêm")]
        Create = 1,

        [Display(Name = "Xóa")]
        Delete = 2,

        [Display(Name = "Sửa")]
        Update = 3,

        [Display(Name = "Cập nhật trạng thái")]
        UpdateStatus = 4,

        [Display(Name = "Di chuyển cơ hội")]
        MoveStep = 5,

        RequestResetPassword = 6,

        ResetPassword = 7,

        ChangePassword = 8,

        Send = 9,

        Login = 10,

        Logout = 11,

        [Display(Name = "Quan tâm")]
        Subscribe = 12,

        [Display(Name = "Hủy quan tâm")]
        Unsubscribe = 13,

        [Display(Name = "Cập  nhật thông tin")]
        UpdateInfo = 14,
        Cancel = 15
    }

    [GsEnum]
    public enum OrderBy : byte
    {
        [Display(Name = "ASC")]
        ASC = 0,

        [Display(Name = "DESC")]
        DESC = 1,
    }

    public class GsEnumAttribute : Attribute { }

    [GsEnum]
    public enum Status : byte
    {
        [Display(Name = "Hoạt động")]
        Active = 1,

        [Display(Name = "Không hoạt động")]
        Inactive = 2,
    }

    [GsEnum]
    public enum MessageType : byte
    {
        [Display(Name = "SMS")]
        Sms = 1,

        [Display(Name = "Email")]
        Email = 2,
    }

    [GsEnum]
    public enum MessageStatus : byte
    {
        [Display(Name = "Lưu tạm thời")]
        Temp = 1,

        [Display(Name = "Đã gửi")]
        Sent = 2,

        [Display(Name = "Đã nhận")]
        Received = 3,

        [Display(Name = "Đã xem")]
        Seen = 4,

        [Display(Name = "Lỗi")]
        Error = 5,
    }

    [GsEnum]
    public enum DeviceType : byte
    {
        [Display(Name = "Desktop")] WebBrowser = 0,
        [Display(Name = "Android")] Android = 1,
        [Display(Name = "Iphone")] Ios = 2,
        [Display(Name = "Windows")] Windows = 3
    }


    [GsEnum]
    public enum WelfareCheckStatus : byte
    {
        [Display(Name = "Đang kiểm tra")]
        Checking = 1,
        [Display(Name = "Chờ duyệt")]
        Pending = 2,
        [Display(Name = "Trả lại")]
        Return = 3,
        [Display(Name = "Hủy bỏ")]
        Cancel = 4,
        [Display(Name = "Đã duyệt")]
        Success = 5,
        [Display(Name = "Đang duyệt")]
        Browsing = 6
    }

    [GsEnum]
    public enum ElectricalStatus : byte
    {
        [Display(Name = "Đang kiểm tra")]
        Checking = 1, //lưu tạm
        [Display(Name = "Chờ duyệt")]
        Pending = 2, //đang duyệt
        [Display(Name = "Chủ quản c2 Đã duyệt")]
        Signer = 3,
        [Display(Name = "Chủ quản c2 trả lại")]
        ReturnSigner = 4,
        [Display(Name = "Chu quản c1 trả lại")]
        ReturnSignerSenior = 5,
        [Display(Name = "Hủy bỏ")]
        Cancel = 6,
        [Display(Name = "Đã duyệt")]
        Success = 7,
        [Display(Name = "Đang duyệt")]
        Browsing = 8
    }




    [GsEnum]
    public enum ParcelType : byte
    {
        [Display(Name = "Hàng hóa/貨品")] Goods = 0,
        [Display(Name = "Văn kiện/文件")] Doccument = 1,
    }

    [GsEnum]
    public enum ManagerStatus : byte
    {
        [Display(Name = "Tạm lưu/暫存")] SaveTemp = 0, //Lưu tạm (Đang nhập hoặc chưa muốn gửi ký)
        [Display(Name = "Chờ ký/呈核中")] WaitSign = 1, //Chờ ký (chủ quản trực tiếp đang xem)
        [Display(Name = "Chờ nhận/待確認")] WaitingReceipt = 2, //Chờ nhận (Thầu đang xem)
        [Display(Name = "Nhà thầu đang nhập/資料處理中")] OutsourcedPerImport = 3, //Thầu nhập (Thầu đã nhận, đang xử lý nhập liệu)
        [Display(Name = "Kiểm duyệt/審核")] Censorship = 4, //Kiểm duyệt (Nhân viên khai đơn đang kiểm duyệt thông tin đơn lần cuối)
        [Display(Name = "Chờ duyệt/審核中")] Pending = 5, //Chờ duyệt (Chủ quản đang xem đơn để kết đơn)
        [Display(Name = "TT Đã duyệt/已核准")] Success = 6,
        [Display(Name = "Trả đơn/退回")] Return = 7, //chủ quản trực tiếp, chủ quản cấp 2 trả đơn
        [Display(Name = "Nhân viên trả đơn/人員退回")] PersonnelReturn = 8,
        [Display(Name = "Thầu trả đơn/外包人員退回")] OutsourcedPerReturn = 9,
        [Display(Name = "Chủ quản trả đơn/上級主管退回")] SupervisorReturn = 10,
        [Display(Name = "Chủ quản c2 hủy đơn/二級主管退回")] SignerSeniorReturn = 11,
        [Display(Name = "Nhân viên Hủy đơn/人員取消")] PersonnelCacel = 12,
        [Display(Name = "Chờ ký/呈核中")] WaitSignSenior = 13,//Chờ C2 ký/呈C2核中
        [Display(Name = "Hoàn tất/完畢")] Finished = 14,

    }

    [GsEnum]
    public enum ExpressType : byte
    {
        [Display(Name = "Trong nước/國內")] Domestic = 0,
        [Display(Name = "Nước ngoài/國外")] Foreign = 1,
    }

    [GsEnum]
    public enum ExpressStatus : byte
    {
        [Display(Name = "Tạm lưu/暫存")] SaveTemp = 0,
        [Display(Name = "Chờ duyệt/審核中")] Pending = 1,
        [Display(Name = "Xác nhận nhận văn kiện/確認收件")] Confirmed = 2,
        [Display(Name = "Hoàn tất/完畢")] Success = 3,
        [Display(Name = "Nhân viên trả đơn/人員退回")] PersonnelReturn = 4
    }

    [GsEnum]
    public enum StatusOrder : byte
    {
        [Display(Name = "Chờ xác nhận")]
        Pending = 1,

        [Display(Name = "Đã xác nhận")]
        Confirm = 2,

        [Display(Name = "Đang chuẩn bị món")]
        Working = 3,

        [Display(Name = "Đang giao hàng")]
        Delivering = 4,

        [Display(Name = "Đã có món ăn")]
        Ready = 5,

        [Display(Name = "Hoàn tất (đã dùng món)")]
        Finish = 6
    }

    [GsEnum]
    public enum MealType : byte
    {
        [Display(Name = "Bữa sáng")]
        Breakfast = 1,

        [Display(Name = "Bữa trưa")]
        Lunch = 2,

        [Display(Name = "Bữa tối")]
        Dinner = 3
    }

    [GsEnum]
    public enum ActionType : byte
    {
        [Display(Name = "Dùng tại chổ/內用")]
        Internal = 1,

        [Display(Name = "Mang đi/外帶")]
        Takeaway = 2
    }

    [GsEnum]

    public enum FoodDayType : byte
    {
        [Display(Name = "Nhà khách/招待所")]
        GuestHouse = 1,

        [Display(Name = "Dùng tại Xưởng/廠內用餐")]
        DiningFactory = 2,

        [Display(Name = "NCC khác")]
        Other = 3,

        [Display(Name = "Đặt ngày lễ/假日訂餐")]
        HolidayReservation = 6,
    }

    [GsEnum]
    public enum CemsStatus : byte
    {
        [Display(Name = "Lưu trữ/儲存")]
        Save = 1,

        [Display(Name = "Chờ duyệt/待簽")]
        Pending = 2,

        [Display(Name = "Trình ký/呈核")]
        Signer = 3,

        [Display(Name = "Hoàn tất/核准")]
        Success = 4,

        [Display(Name = "Trả đơn/退回")]
        Return = 5, //cq truc tiep (zhiban zhuguan)

        [Display(Name = "Trả đơn/退回")]
        ReturnManager = 6, //

        [Display(Name = "Trả đơn/退回")]
        ReturnSenior = 7, //cq cap cao tra don 課長 (zhuzhang)

        [Display(Name = "OA-FPG/電子")]
        ElectForm = 8, //將 STATUS=3 轉換為 STATUS=8（從 APP 同步到 電子表單 時）。

    }

    [GsEnum]
    public enum CemsType : byte
    {
        [Display(Name = "Bình thường/正常")]
        Normal = 1,

        [Display(Name = "Bất thường/異常")]
        UnNormal = 2,

        [Display(Name = "N/A")]
        NoStatus = 3,
        [Display(Name = "N/A")]
        Default = 4

    }

    [GsEnum]
    public enum IncidentStatus : byte
    {
        [Display(Name = "Lưu trữ/儲存")]
        Save = 1,

        [Display(Name = "Chờ duyệt/待簽")]
        Pending = 2,

        //[Display(Name = "Trình ký/呈核")]
        [Display(Name = "Đã báo/已報案")]
        Signer = 3,

        [Display(Name = "Hoàn tất/核准")]
        Success = 4,

        [Display(Name = "Trả đơn/退回")]
        Return = 5, //cq truc tiep (zhiban zhuguan)

        [Display(Name = "Trả đơn/退回")]
        ReturnManager = 6, //

        [Display(Name = "Trả đơn/退回")]
        ReturnSenior = 7, //cq cap cao tra don 課長 (zhuzhang)

        [Display(Name = "OA-FPG/電子")]
        ElectForm = 8, //將 STATUS=2 轉換為 STATUS=8（從 APP 同步到 電子表單 時）。

    }

    [GsEnum]
    public enum ReasonCard : byte
    {
        [Display(Name = "Quên thẻ/識別證忘攜帶")]
        A = 1,

        [Display(Name = "Mất thẻ/識別證遺失")]
        B = 2,

        [Display(Name = "Hỏng thẻ/識別證無法使用")]
        C = 3,
    }

    [GsEnum]
    public enum CompanyInfo : byte
    {
        [Display(Name = "LG-河静鋼鐵")]
        LG = 1,

        [Display(Name = "LT-山陽港")]
        LT = 2,

        [Display(Name = "LP-明德基金")]
        LP = 3,
    }

     [GsEnum]
    public enum StatusCard : byte
    {
        [Display(Name = "Lưu trữ/存儲")]
        TempStorage = 1,

        [Display(Name = "Phát thẻ/發卡")]
        StartCard = 2,

        [Display(Name = "Nhận lại thẻ/回收卡")]
        EndCard = 3,
    }
}