using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class MgVehicle
    {
        [Key]
        [MaxLength(10)]
        public string Code { get; set; } //biển số xe

        [MaxLength(10)]
        public string UserName { get; set; }

        [MaxLength(50)]
        public string OwnerName { get; set; }

        [MaxLength(10)]
        public string Phone { get; set; }

        [MaxLength(1)]
        public string VehicleType { get; set; } //1-xemay 2-oto 3-other

        public virtual ICollection<MgVehicleIncident> Incidents { get; set; }
    }

    public class MgVehicleIncident
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(10)]
        public string Code { get; set; }

        [MaxLength(1000)]
        public string Description { get; set; }

        [MaxLength(300)]
        public string ImageUrl { get; set; }

        [MaxLength(21)]
        public DateTime CreateDate { get; set; } = DateTime.UtcNow;

        [MaxLength(10)]
        public string Creator { get; set; }
        
        [MaxLength(50)]
        public string CreatorName { get; set; }

        [MaxLength(1)]
        public string VehicleType { get; set; } //1-xemay 2-oto 3-other

        [ForeignKey("Code")]
        public virtual MgVehicle MgVehicle { get; set; }

        [MaxLength(1)]
        public string Flag { get; set; }
        
    }
    
}