using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace GsHoangAnh.Api.Models
{
    public class ApplicationUser : IdentityUser<int>
    {

        [Display(Name = "Ảnh đại diện")]
        [MaxLength(300)]
        public string Avatar { get; set; }

        [MaxLength(300)]
        public string AvatarRoot { get; set; }

        [MaxLength(100)]
        [Display(Name = "Họ tên")]
        public string FullName { get; set; }

        [Display(Name = "Giới thiệu")]
        [MaxLength(300)]
        public string Description { get; set; }

        [MaxLength(20)]
        public string IdentityNumber { get; set; }
        public DateTime? Birthday { get; set; }

        [Display(Name = "Giới tính")]
        public Gender? Gender { get; set; }

        [Display(Name = "Ngày tham gia")]
        public DateTime JoinDate { get; set; }

        [Display(Name = "Trạng thái")]
        public IdentityStatus Status { get; set; }

        public bool IsPc { get; set; } = false; //0 = no; 1 = PC

        public virtual ICollection<NotificationUser> Notifications { get; set; }

        public virtual ICollection<UserRole> Roles { get; } = new List<UserRole>();

        public virtual ICollection<IdentityUserClaim<int>> Claims { get; } = new List<IdentityUserClaim<int>>();

        public virtual ICollection<IdentityUserLogin<int>> Logins { get; } = new List<IdentityUserLogin<int>>();


        [MaxLength(6)]
        public string ResetCode { get; set; } //dùng để xác nhận là muốn đổi mật khẩu

        [MaxLength(8)]
        public string DepartmentCode { get; set; }
        [MaxLength(25)]
        public string DepartmentName { get; set; }
        [MaxLength(8)]
        public string CompanyCode { get; set; }

        [MaxLength(15)]
        public string CardNo { get; set; }

        public int CardChanged { get; set; }

        [MaxLength(100)]
        public string FullNameVi { get; set; }

        [MaxLength(300)]
        public string DesUser { get; set; }
    }


    public class Role : IdentityRole<int>
    {
        // [Key]
        // public int Id { get; set; }

        [MaxLength(100)]
        public string PositionName { get; set; }

        [MaxLength(300)]
        public string Description { get; set; }

        public int? DepartmentId { get; set; }

        public int? ParentId { get; set; }

        public IdentityStatus Status { get; set; }

        public virtual ICollection<UserRole> Users { get; set; }

        public virtual ICollection<IdentityRoleClaim<int>> Claims { get; set; }

        [ForeignKey("DepartmentId")]
        public virtual Department Department { get; set; }

        [ForeignKey("ParentId")]
        public virtual Role Parent { get; set; }
        public virtual ICollection<Role> Childs { get; set; }

    }

    public class UserRole : IdentityUserRole<int>
    {
        [ForeignKey("RoleId")]
        public virtual Role Role { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }
    }

}