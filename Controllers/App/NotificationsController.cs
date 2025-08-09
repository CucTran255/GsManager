using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/notifications")]
    public class NotificationsController : BaseController
    {
        FirebaseService fbService;

        public NotificationsController(FirebaseService fbService)
        {
            this.fbService = fbService;
        }

        public ActionResult NonAction()
        {
            return null;
        }



        [HttpGet("newcount")]
        public async Task<int> GetNewCount()
        {

            return await db.NotificationUsers
                .CountAsync(item => item.UserId == CurrentUserId && item.Status == NotificationStatus.New);
        }

        [HttpGet]
        public async Task<IActionResult> GetList(int offset = 0)
        {

            var newCount = await GetNewCount();
            var number = 20;

            var query = db.NotificationUsers
                .Where(item => item.UserId == CurrentUserId && item.Status != NotificationStatus.Closed)
                .OrderByDescending(item => item.Notification.CreateDate);

            var total = await query.CountAsync();

            var list = await query
                .Select(item => new ClientNotification
                {
                    Id = item.Notification.Id,
                    Link = item.Notification.Link,
                    Image = item.Notification.Creator.Avatar,
                    Content = item.Notification.Content,
                    Date = item.Notification.CreateDate,
                    Title = item.Notification.Creator.FullName,
                    UserName = item.Notification.Creator.UserName,
                    Status = item.Status
                })
                .Skip(offset).Take(number)
                .ToListAsync();

            return Ok(new
            {
                offset = offset + list.Count,
                total = total,
                items = list
            });
        }

        [HttpGet("deviceList")]
        public async Task<IActionResult> DeviceList()
        {
            return Ok(await db.Devices.ToListAsync());
        }

        [HttpPost("mark/received/{id:int}")]
        public async Task<IActionResult> MarkAsReceived(int id)
        {

            var list = await db.NotificationUsers.Where(item =>
                id == item.NotificationId &&
                item.Status == NotificationStatus.New &&
                item.UserId == CurrentUserId
            ).ToListAsync();

            list.ForEach(item => item.Status = NotificationStatus.Viewed);
            await db.SaveChangesAsync();

            return Success();
        }


        [HttpPost("mark/received/all")]
        public async Task<IActionResult> MarkAsReceivedAll()
        {

            var list = await db.NotificationUsers.Where(item =>
                item.Status == NotificationStatus.New &&
                item.UserId == CurrentUserId
            ).ToListAsync();

            list.ForEach(item => item.Status = NotificationStatus.Viewed);
            await db.SaveChangesAsync();

            return Success();
        }


        [HttpPost("mark/read/{id:int}")]
        public async Task<IActionResult> MarkAsRead(int id)
        {

            var list = await db.NotificationUsers.Where(item =>
                id == item.NotificationId &&
                item.Status != NotificationStatus.Clicked &&
                item.Status != NotificationStatus.Closed &&
                item.UserId == CurrentUserId
            ).ToListAsync();

            list.ForEach(item => item.Status = NotificationStatus.Clicked);
            await db.SaveChangesAsync();

            return Success();
        }

        [HttpPost("mark/read/all")]
        public async Task<IActionResult> MarkAsReadAll()
        {

            var list = await db.NotificationUsers.Where(item =>
                item.Status != NotificationStatus.Clicked &&
                item.Status != NotificationStatus.Closed &&
                item.UserId == CurrentUserId
            ).ToListAsync();

            list.ForEach(item => item.Status = NotificationStatus.Clicked);
            await db.SaveChangesAsync();

            return Success();
        }

        [HttpPost("close")]
        public async Task<IActionResult> Close([FromBody] int[] id)
        {
            if (id != null)
            {
                var list = await db.NotificationUsers.Where(item => id.Contains(item.NotificationId)).ToListAsync();
                list.ForEach(item => item.Status = NotificationStatus.Closed);
                await db.SaveChangesAsync();
            }
            return Ok(new { success = true });
        }

        [HttpDelete]
        public async Task<IActionResult> Delete([FromBody] int[] id)
        {
            if (id != null)
            {
                var list = await db.NotificationUsers.Where(item => id.Contains(item.NotificationId)).ToListAsync();
                db.NotificationUsers.RemoveRange(list);
                await db.SaveChangesAsync();
            }
            return Ok(new { success = true });
        }

        [HttpPost("token")]
        public async Task<IActionResult> AddToken([FromBody] Device body)
        {
            int uid = CurrentUserId;
            var found = await db.Devices.FirstOrDefaultAsync(d => d.Token == body.Token);
            if (found != null)
            {
                if (!string.IsNullOrWhiteSpace(body.Model))
                    found.Model = body.Model;
                found.UserId = uid;
                found.LastConnection = DateTime.Now;
                found.Type = body.Type;

                await db.SaveChangesAsync();

                return Ok(new { success = true, message = "Token has been updated" });
            }
            else
            {
                found = new Device
                {
                    Model = body.Model,
                    Token = body.Token,
                    Type = body.Type,
                    LastConnection = DateTime.Now,
                    UserId = CurrentUserId
                };

                db.Devices.Add(found);

                await db.SaveChangesAsync();

                return Ok(new { success = true, message = "Token has been added" });
            }
        }

        [HttpDelete("token")]
        public async Task<IActionResult> DeleteToken([FromBody] Device body)
        {
            var found = await db.Devices.FirstOrDefaultAsync(d => d.Token == body.Token);
            if (found != null)
            {
                db.Devices.Remove(found);

                await db.SaveChangesAsync();

                return Ok(new { success = true });
            }
            return Ok();
        }

        [HttpPost("tokenRemove")]
        public async Task<IActionResult> DeleteTokenRemove([FromBody] Device body)
        {
            // var found = await db.Devices.FirstOrDefaultAsync(d => d.Token == body.Token);
            // if (found != null)
            // {
            //     db.Devices.Remove(found);

            //     await db.SaveChangesAsync();

            //     return Ok(new { success = true });
            // }
            return Ok();
        }

        [HttpPost("push/{id}")]
        public async Task<IActionResult> Push(int id, [FromBody] dynamic data)
        {
            await fbService.PushNotificationAsync(new[] { id }, data);

            return Ok();
        }
    }
}