using System;

namespace GsHoangAnh.Api.Models
{
    public class WelfareCheckBody
    {
        public string Code { get; set; }

        //Người tạo đơn
        public string CreatorUserName { get; set; }
        //Người xác nhận
        public string ConfirmedUserName { get; set; }

        public bool SelfCheck { get; set; }

        public DateTime DateCheck { get; set; }


        public WelfareCheckStatus Status { get; set; }

        public DateTime CreateDate { get; set; }

        public string WelfareCheckTypeCode { get; set; }
        public string WelfareCheckTypeNameVi { get; set; }
        public string WelfareCheckTypeNameTw { get; set; }
        
        public string DepartmentInspectedCode { get; set; }
        public string DepartmentInspectedNameVi { get; set; }
        public string DepartmentInspectedNameTw { get; set; }

        public string DepartmentCheckCode { get; set; }
        public string DepartmentCheckNameVi { get; set; }
        public string DepartmentCheckNameTw { get; set; }
        
    }
}