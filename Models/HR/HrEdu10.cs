using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class HrEdu10
    {
        [Key]
        [MaxLength(20)]
        public string Code { get; set; } //ALG-ALL-2025-03-0101 or BLG-200-2025-04-0203 (tiết kiệm dung lượng nên dùng 20)

        public DateTime CreateDate { get; set; }

        [MaxLength(300)]
        public string Subject { get; set; }

        [MaxLength(15)]
        public string DocId { get; set; }

        [MaxLength(10)]
        public string Creator { get; set; }
        [MaxLength(55)]
        public string CreatorName { get; set; }
        [MaxLength(10)]
        public string Signer { get; set; }
        [MaxLength(55)]
        public string SignerName { get; set; }

        public string Members { get; set; } //lưu những ng đã ký nếu đó là bộ phận hoặc tổ (VNW-HoTen-DateTime: VNW0014502-202505161033 cách nhau bởi dấu ,)

        [MaxLength(500)]
        public string SentDeparts { get; set; } //lưu lại những bộ phận đã tự động gửi DOC này phát note, app cho nhân viên của bp đó rồi (2000; A720;..)

        public virtual ICollection<HrEdu10Detail> Details { get; set; }
    }

    public class HrEdu10Detail
    {
        [Key]
        [MaxLength(22)]
        public string Code { get; set; } 

        public int Order { get; set; }
        
        [MaxLength(4024)]
        public string NameVi { get; set; }

        [MaxLength(2500)]
        public string NameTw { get; set; }

        [MaxLength(20)]
        public string HrEdu10Code { get; set; }        

        [ForeignKey("HrEdu10Code")]
        public virtual HrEdu10 HrEdu10 { get; set; }
    }

}
