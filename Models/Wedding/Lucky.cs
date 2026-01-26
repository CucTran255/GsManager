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
    public class Lucky
    {
        [Key]
        public string Code { get; set; }
        [MaxLength(100)]
        public string FullName { get; set; }
        [MaxLength(5)]
        public string DepartmentCode { get; set; }
        [MaxLength(100)]
        public string DepartmentName { get; set; }

        public DateTime CreateDate { get; set; }

    }


}