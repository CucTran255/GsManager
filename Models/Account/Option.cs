using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Option
    {
        [Key]
        [MaxLength(50)]
        [Display(Name = "Tên")]
        public string Name { get; set; }

        [Display(Name = "Giá trị")]
       // [Column(TypeName = "jsonb")]
        public string Value { get; set; }
    }
}
