using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GsHoangAnh.Api.Models
{
    public class Wedding
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(100)]
        public string FullName { get; set; }

        [MaxLength(12)]
        public string Phone { get; set; }

        [MaxLength(100)]
        public string Position { get; set; }
        
        public int Quantity { get; set; }

        public DateTime JoinDate { get; set; }
    }
}