using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GsHoangAnh.Api.Models;

public class CemsCheckBody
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
    [MaxLength(5)]
    public string CheckTime { get; set; }

    public CemsStatus Status { get; set; }

    public DateTime CreateDate { get; set; }

    public virtual ICollection<CemsCheckListBody> List { get; set; }
    //

    [MaxLength(4)]
    public string ParentCode { get; set; } //ParentFactory

    [MaxLength(4)]
    public string ChildrenCode { get; set; } //ChildrenFactory

    //link image
    public string LinkImage { get; set; }
    public string LinkImageRemove { get; set; }

    public bool IsFirst { get; set; } //auto-create: chỉ lưu parentCode, childrenCode, checkDate, checkTime.

}

public class CemsCheckListBody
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
    public string Images { get; set; } //mỗi ảnh cách nhau dấu ;

    [MaxLength(4)]
    public string ParentCode { get; set; } //ParentCheckTemp

    [MaxLength(4)]
    public string ChildrenCode { get; set; } //ChildrenCheckTemp

    public string Note { get; set; }

    public string LinkImage { get; set; }
    public string LinkImageRemove { get; set; }
}

public class CemsFactoryUserBody
{
    public string Code { get; set; }

    public string UserNameUpdate { get; set; }

    public string UserNameRemove { get; set; }
    public bool? IsDirect { get; set; }
}

public class CemsFactoryYourUserBody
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

    public string Code { get; set; }
    public string NameVi { get; set; }
    public string NameTw { get; set; }
    public string ParentCode { get; set; }

}

