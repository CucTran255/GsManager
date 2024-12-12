using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace GsHoangAnh.Api.Models
{
    public class Department
    {
        public int Id { get; set; }

        public int Order { get; set; }

        [MaxLength(15)]
        public string Code { get; set; }

        [Display(Name = "Tên Tiếng Việt")]
        [MaxLength(255)]
        public string NameVi { get; set; }

        [Display(Name = "Tên Tiếng Anh")]
        [MaxLength(255)]
        public string NameEn { get; set; }

        [Display(Name = "Tên Đài loan")]
        [MaxLength(255)]
        public string NameTw { get; set; }

        public int? ParentId { get; set; }

        [MaxLength(10)]
        public string CompanyCode { get; set; }

        [Display(Name = "Mô tả")]
        [MaxLength(300)]
        public string Description { get; set; }

        [Display(Name = "Trạng thái")]
        public DepartmentStatus Status { get; set; }

        [ForeignKey("ParentId")]
        public virtual Department Parent { get; set; }

        public virtual ICollection<Department> Childs { get; set; }
        public virtual ICollection<Role> Roles { get; set; }

    }
}