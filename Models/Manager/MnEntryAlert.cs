using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class MnEntryAlert
    {
        [Key]
        public int Id { get; set; } //biển số xe

        [MaxLength(10)]
        public string PSDAT { get; set; }

        [MaxLength(2)]
        public string CO { get; set; }

        [MaxLength(4)]
        public string DP { get; set; }

        [MaxLength(10)]
        public string EMPID { get; set; }

        [MaxLength(500)]
        public string CONT1 { get; set; }

        [MaxLength(500)]
        public string CONT2 { get; set; }

        [MaxLength(500)]
        public string CONT3 { get; set; }

        [MaxLength(500)]
        public string CONT4 { get; set; }

        [MaxLength(500)]
        public string CONT5 { get; set; }

        [MaxLength(10)]
        public string TIME { get; set; }

        [MaxLength(1)]
        public string FLAG { get; set; }

        public string EMPIDS { get; set; }
    }

}