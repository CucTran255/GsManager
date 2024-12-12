using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Notification
    {
        public int Id { get; set; }

        [MaxLength(500)]
        public string Content { get; set; }

        [MaxLength(200)]
        public string Link { get; set; }

        public string Data { get; set; }

        public int? UserId { get; set; }

        public NotificationType Type { get; set; }

        public DateTime CreateDate { get; set; }

        public virtual ICollection<NotificationUser> Users { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser Creator { get; set; }

    }

    public class NotificationUser
    {
        [Key]
        public int Id { get; set; }
        public int NotificationId { get; set; }

        public int UserId { get; set; }

        public NotificationStatus Status { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("NotificationId")]
        public virtual Notification Notification { get; set; }
    }



    public class ClientNotification
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string Content { get; set; }

        public string Image { get; set; }

        public string Link { get; set; }

        public string UserName { get; set; }

        public int Badge { get; set; }

        public NotificationStatus Status { get; set; }

        public DateTime Date { get; set; }

    }

    public class HttpV1Body
    {
        public string id { get; set; }

        public string title { get; set; }

        public string body { get; set; }

        public string image { get; set; }

        public string link { get; set; }

        public string username { get; set; }

        public string badge { get; set; }

        public string status { get; set; }

        public string date { get; set; }
        public string token { get; set; }

    }
}
