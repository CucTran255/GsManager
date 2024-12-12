using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class ManagerDepartment
    {
        [Key]
        [MaxLength(4)]
        public string Code { get; set; }

        public int Order { get; set; }

        [MaxLength(150)]
        public string NameVi { get; set; }

        [MaxLength(50)]
        public string NameTw { get; set; }

        public Status Status { get; set; }
    }
}