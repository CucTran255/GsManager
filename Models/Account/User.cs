using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api.Models
{
    public class YourUser
    {
        [Key]
        public int Id { get; set; }
        
        [MaxLength(10)]
        public string UserName { get; set; }
        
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
}
