using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.Globalization;
using ClosedXML.Excel;
using System.IO;
using System.Data;
using Redsand.Site.Services;
using Microsoft.AspNetCore.Hosting;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class MessagesController : BaseController
    {
        private int userId;
        private string userName;
        private string rootPath;
        private int total = 0;
        private int rowOffset = 0;
        private int totalError = 0;
        private int totalSuccess = 0;
        private Guid importKey;
        private Dictionary<int, List<string>> errorList;
        private ApplicationDbContext db = null;
        private MessageService msgService;

        public MessagesController(
            IHttpContextAccessor httpContextAccessor,
            MessageService msgService,
            IHostingEnvironment env)
        {
            this.msgService = msgService;
            this.userId = httpContextAccessor.HttpContext.User.GetUserId();
            this.userName = httpContextAccessor.HttpContext.User.Identity.Name;
            this.rootPath = string.IsNullOrWhiteSpace(env.WebRootPath) ? "" : env.WebRootPath.Replace("\\", "/").TrimEnd('/');
        }

        // [HttpPost]
        // public async Task<IActionResult> SendMessage([FromBody] ChatMessageDto dto)
        // {
        //     // Lưu message vào database ở đây
        //     await SaveMessageToDatabase(dto);

        //     // Gửi realtime qua SignalR
        //     await msgService.SendMessageAsync(dto.ToUser, "text", new
        //     {
        //         from = dto.FromUser,
        //         message = dto.Message
        //     });

        //     return Ok();
        // }

        private async Task BeginAsync()
        {
            await msgService.SendMessageAsync(userName, "CUSTOMER_SYNCAPI", new
            {
                action = "begin",
                totalRow = this.total - this.rowOffset,
                totalSuccess = 0,
                totalError = 0,
                importKey = this.importKey
            },"");
        }

        private async Task EndAsync(string fileUrl)
        {
            await msgService.SendMessageAsync(userName, "CUSTOMER_SYNCAPI", new
            {
                action = "end",
                errorList = this.errorList.Any() ? this.errorList : null,
                attachmentUrl = fileUrl,
                rowIndex = this.total - this.rowOffset,
                totalRow = this.total - this.rowOffset,
                totalSuccess = this.totalSuccess,
                totalError = this.totalError,
                importKey = this.importKey
            },"");
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageDto input)
        {
            if (string.IsNullOrEmpty(input.ToUser) || string.IsNullOrEmpty(input.Message))
                return BadRequest("Missing toUser or message");

            var fromUser = CurrentUserName;// User.Identity.Name; // lấy user từ context, không cho client gửi

            await msgService.SendMessageAsync(
                toUser: input.ToUser,
                type: "text",
                data: input.Message,
                fromUser: CurrentUserName
            );

            return Ok(new { success = true });
        }

        [HttpPost("send1")]
        public async Task<IActionResult> SendMessage1([FromBody] ChatMessageDto dto)
        {
            // // 1. Lưu tin nhắn vào DB (bạn có thể thay thế theo Entity thực tế)
            // var message = new ChatMessage
            // {
            //     FromUser = dto.FromUser,
            //     ToUser = dto.ToUser,
            //     Message = dto.Message,
            //     SentAt = dto.SentAt,
            //     Type = dto.Type
            // };

            // db.ChatMessages.Add(message);
            // await db.SaveChangesAsync();

            // 2. Gửi realtime qua SignalR
            // await msgService.SendMessageAsync(dto.ToUser, dto.Type, new
            // {
            //     from = dto.FromUser,
            //     message = dto.Message,
            //     sentAt = dto.SentAt
            // });

            // Gửi realtime qua SignalR
            await msgService.SendMessageAsync(dto.ToUser, dto.Type, new
            {
                message = dto.Message
            }, fromUser: dto.FromUser);

            return Ok();
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile([FromForm] IFormFile file, [FromForm] string toUser)
        {
            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(rootPath, "uploads", fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var fileUrl = $"{Request.Scheme}://{Request.Host}/uploads/{fileName}";

            await msgService.SendMessageAsync(toUser, "file", new
            {
                from = userName,
                url = fileUrl,
                fileName = file.FileName
            },"");

            return Ok(new { url = fileUrl });
        }


    }
}