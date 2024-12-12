using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class CemsFactory
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }

        [MaxLength(100)]
        public string NameVi { get; set; }

        [MaxLength(50)]
        public string NameTw { get; set; }

        public int Order { get; set; }

        [MaxLength(4)]
        public string? ParentCode { get; set; } // Nullable ParentCode để cho phép giá trị null

        // Khóa ngoại tự tham chiếu đến chính CemsFactory
        [ForeignKey("ParentCode")]
        public virtual CemsFactory? Parent { get; set; } // Quan hệ đến cha, có thể null

        // Tập hợp các thực thể con (children)
        public virtual ICollection<CemsFactory>? Childs { get; set; } // Tập hợp các thực thể con

        /// <summary>
        /// 直属主管。值班主管。
        /// 例如：VNW0014500;VNW0014501///
        /// </summary>
        [MaxLength(300)]
        public string Directs { get; set; }

        /// <summary>
        /// 課長。
        /// /// 例如：VNW0014500;VNW0014501///
        /// </summary>

        [MaxLength(300)]
        public string Chiefs { get; set; }
    }

    public class CemsCheckTemp
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }

        [MaxLength(250)]
        public string NameVi { get; set; }

        [MaxLength(150)]
        public string NameTw { get; set; }

        public int Order { get; set; }

        [MaxLength(4)]
        public string? ParentCode { get; set; }

        [ForeignKey("ParentCode")]
        public virtual CemsCheckTemp? Parent { get; set; }

        public virtual ICollection<CemsCheckTemp>? Childs { get; set; } // Tập hợp các thực thể con
    }

    public class CemsCheck
    {
        [Key]
        [MaxLength(18)] //BP-2024-09-17-1404-40-66
        public string Code { get; set; }

        [MaxLength(10)]
        public string Creator { get; set; }

        [MaxLength(20)]
        public string CreatorName { get; set; }

        [MaxLength(10)]
        public string Checker { get; set; }

        [MaxLength(20)]
        public string CheckerName { get; set; }

        [MaxLength(10)]
        public string Approver { get; set; }

        [MaxLength(20)]
        public string ApproverName { get; set; }

        public DateTime CheckDate { get; set; }

        public CemsStatus Status { get; set; }

        public DateTime CreateDate { get; set; }

        public virtual ICollection<CemsCheckList> CemsCheckLists { get; set; }
        //

        [MaxLength(4)]
        public string ParentCode { get; set; }

        [MaxLength(4)]
        public string ChildrenCode { get; set; }

        [ForeignKey("ParentCode")]
        public virtual CemsFactory ParentFactory { get; set; }

        [ForeignKey("ChildrenCode")]
        public virtual CemsFactory ChildrenFactory { get; set; }
    }

    /// <summary>
    /// Dữ liệu dạng:
    /// 1.Hạng mục kiểm tra - a. chi tiết tiêu chuẩn kiểm tra ///
    /// 1.Hạng mục kiểm tra - b. chi tiết tiêu chuẩn kiểm tra ///
    /// 1.Hạng mục kiểm tra - c. chi tiết tiêu chuẩn kiểm tra ///
    /// 2.Hạng mục kiểm tra - a. chi tiết tiêu chuẩn kiểm tra ///
    /// 2.Hạng mục kiểm tra - b. chi tiết tiêu chuẩn kiểm tra ///
    /// </summary>
    public class CemsCheckList
    {
        [Key]
        [MaxLength(20)] //BP-2024-09-17-1404-40-66-TT
        public string Code { get; set; }

        public int Order { get; set; }

        [MaxLength(18)]
        public string CemsCheckCode { get; set; }

        public CemsType CemsType { get; set; }
        [MaxLength(300)]
        public string Reason { get; set; }
        [MaxLength(300)]
        public string ProblemSolve { get; set; }

        [MaxLength(300)]
        public string Note { get; set; }

        [MaxLength(300)]
        public string Images { get; set; } //mỗi ảnh cách nhau dấu ;

        [MaxLength(4)]
        public string ParentCode { get; set; }

        [MaxLength(4)]
        public string ChildrenCode { get; set; }

        [ForeignKey("ParentCode")]
        public virtual CemsCheckTemp ParentCheckTemp { get; set; }

        [ForeignKey("ChildrenCode")]
        public virtual CemsCheckTemp ChildrenCheckTemp { get; set; }

        [ForeignKey("CemsCheckCode")]
        public virtual CemsCheck CemsCheck { get; set; }
    }
}