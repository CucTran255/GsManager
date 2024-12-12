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
    public class UserBody
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string FullNameVi { get; set; }
        public string DepartmentCode { get; set; }
        public string DepartmentName { get; set; }
        public string Password { get; set; }
        public string RePassword { get; set; }
        public string Phone { get; set; }
        public string IdentityNumber { get; set; }

        [EmailAddress]
        public string Email { get; set; }

        public string CardNo { get; set; }

        public int CardChanged { get; set; }

        public string Description { get; set; }
        public DateTime JoinDate { get; set; }
        public DateTime? Birthday { get; set; }


        public IdentityStatus Status { get; set; }
    }

    public class RoleBody
    {
        public int Id { get; set; }

        public int? ParentId { get; set; }
        public string PositionName { get; set; }
        public string Description { get; set; }
        public IdentityStatus Status { get; set; }
        public int? DepartmentId { get; set; }
    }

    public class Role2Body
    {
        public int Id { get; set; }

        public string Name { get; set; }
        public string PositionName { get; set; }
    }

    public class UserProfileBody
    {
        public int Id { get; set; }

        public string FullName { get; set; }

        [EmailAddress]
        public string Email { get; set; }

        public string Phone { get; set; }

        public string Description { get; set; }
        public int? ProvinceId { get; set; } //lưu trữ tỉnh thành phố của một nhân viên
        public int? WardWordId { get; set; }  //trong xưởng: Nơi làm việc
        public int? WardCompanyId { get; set; } //trong xưởng: Nơi ở
        public int? WardId { get; set; }  //Ngoài xưởng: Địa điểm nhà ở (xã/phường)
        public int? DistrictId { get; set; } //Ngoài xưởng: Quận, Huyện
        public string CompanyAddress { get; set; } //Tên dãy nhà ký túc xá, số phòng
        public string HomeAddress { get; set; } //Tên đường/tổ dân phố, số nhà/thôn/xóm
    }

    public class UserProfileBody2
    {
        public int Id { get; set; }
        public string Phone { get; set; }
        public string CompanyAddress { get; set; } //số phòng
        public string HomeAddress { get; set; } //Tên đường/tổ dân phố, số nhà/thôn/xóm
        public DateTime CreateDate { get; set; }
        public int UserId { get; set; }


        public int? WardWordId { get; set; }
        public string WardWordVi { get; set; }
        public string WardWordTw { get; set; }

        public int? WardCompanyId { get; set; }
        public string WardCompanyVi { get; set; }
        public string WardCompanyTw { get; set; }


        public int? WardId { get; set; }  //Ngoài xưởng: Địa điểm nhà ở (xã/phường)

        public string WardVi { get; set; }
        public string WardTw { get; set; }

        public int? DistrictId { get; set; } //Ngoài xưởng: Quận, Huyện

        public string DistrictVi { get; set; }
        public string DistrictTw { get; set; }


        public int? ProvinceId { get; set; } //Ngoài xưởng: lưu trữ tỉnh thành phố của một nhân viên

        public string ProvinceVi { get; set; }
        public string ProvinceTw { get; set; }
    }

    public class UserMetasBody
    {
        public JObject Metas { get; set; }
    }

    public class ChangePasswordBody
    {
        public string Password { get; set; }

        public string NewPassword { get; set; }

        public string RePassword { get; set; }
    }

    public class ResetPasswordBody
    {
        public string Email { get; set; }

        public string Code { get; set; }

        public string NewPassword { get; set; }

        public string RePassword { get; set; }
    }

    public class LoginViewModel
    {
        public string UserName { get; set; }

        public string Password { get; set; }

        public bool Remember { get; set; }

        public bool Mobile { get; set; }

        public int AppId { get; set; }
        public string Device { get; set; }
    }

    public class LoginOAModel
    {
        public string username { get; set; }

        public string password { get; set; }
    }

    public class LoginResultModel
    {
        public bool success { get; set; }

        public string access_token { get; set; }
        public string expires_in { get; set; }
    }

/// <summary>
/// UserHumanResourcesModel = HR
/// </summary>
    public class UserHuResModel
    {
        public string CompanyCode { get; set; }

        public string DepartmentCode { get; set; }
        public string DepartmentName { get; set; }
        public string EmployeeId { get; set; }
        public string Name { get; set; }
        //
        public string NewDutyId { get; set; }
        public string NewDutyName { get; set; }
        //
        public string Manager { get; set; }
        public string ManagerName { get; set; }
        public string Agent1 { get; set; }
        public string AgentName1 { get; set; }
        public string Agent2 { get; set; }
        public string AgentName2 { get; set; }

        public string Agent3 { get; set; }
        public string AgentName3 { get; set; }

        public string Agent4 { get; set; }
        public string AgentName4 { get; set; }

        public string Agent5 { get; set; }
        public string AgentName5 { get; set; }

        public string Telephone { get; set; }
    }

    // Upload model
    public class UploadBody
    {
        public UploadBody()
        {
            Path = DateTime.Now.ToString("yyyyMM");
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

        public int? ThumbnailWidth { get; set; }
        public int? ThumbnailHeight { get; set; }

        public int? ImageQuality { get; set; }
        public bool Optimize { get; set; }
        public GsImageResizeMode ResizeMode { get; set; }

    }

    // Upload model
    public class SaveImageUrlBody
    {
        public SaveImageUrlBody()
        {
            Path = DateTime.Now.ToString("yyyy/MM");
            CreateThumbnail = false;
            InsertDb = false;
        }

        public string UrlDownload { get; set; }

        public string Path { get; set; }
        public bool Overwrite { get; set; }
        public bool CreateThumbnail { get; set; }
        public bool InsertDb { get; set; }
        public string ChangeNameTo { get; set; }

        public int? ImageWidth { get; set; }
        public int? ImageHeight { get; set; }

        public int? ThumbnailWidth { get; set; }
        public int? ThumbnailHeight { get; set; }

        public int? ImageQuality { get; set; }
        public bool Optimize { get; set; }

        public GsImageResizeMode ResizeMode { get; set; }

    }

    public class DepartmentBody
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }

        [MaxLength(150)]
        [Required]
        public string Name { get; set; }
        public int? ParentId { get; set; }

        [MaxLength(300)]
        public string Description { get; set; }
        public DepartmentStatus Status { get; set; }
    }

    [NotMapped]
    public class UserHoangAnhBody
    {
        public string UserName { get; set; }
        public string Admin { get; set; }
        public string Password { get; set; }
    }
    // Other ...
    public class UserPositionBody
    {
        public int Id { get; set; }
        public DateTime HealthDate { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string CompanyCode { get; set; }
        public string DepartmentCode { get; set; }
        public string DepartmentName { get; set; }
        public string PositionVi { get; set; } //địa điểm quản chế
        public string PositionTw { get; set; }

        public IdentityStatus Status { get; set; }
    }

    public class UserMailBody
    {
        public string Phone { get; set; }
        public string Email { get; set; }
        public string UserName { get; set; }
    }

    public class UserDisplayBody
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Avatar { get; set; }
        public string Description { get; set; }
        public string Phone { get; set; }

        public string Email { get; set; }

        public string Province { get; set; }

        public string SchoolName { get; set; }

        public string MemberType { get; set; }

        public IdentityStatus Status { get; set; }
    }
}