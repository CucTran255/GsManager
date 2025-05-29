using System;
using System.Threading.Tasks;
using GsHoangAnh.Api.Hubs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;

namespace Redsand.Site.Services
{
    public class MessageService
    {
        private readonly IHubContext<MessageHub> hubcontext;
        private readonly string host;

        public MessageService(IHubContext<MessageHub> hubcontext, IHttpContextAccessor httpContext)
        {
            var requestHost = httpContext.HttpContext.Request.Host;
            this.hubcontext = hubcontext;
            this.host = (requestHost.Port == 80 || requestHost.Port == 443) ? requestHost.Host : requestHost.ToString();
        }

        public async Task SendMessageAsync(string toUser, string type, object data, string fromUser)
        {
            if (string.IsNullOrEmpty(fromUser))
                throw new ArgumentNullException(nameof(fromUser));

            var payload = new
            {
                fromUser,
                type,
                data,
                sentAt = DateTime.UtcNow
            };

            // Gửi cho người nhận
            await hubcontext.Clients.User(toUser).SendAsync("ReceiveMessage", payload);

            // Gửi lại cho người gửi (nếu khác người nhận)
            if (fromUser != toUser)
            {
                await hubcontext.Clients.User(fromUser).SendAsync("ReceiveMessage", payload);
            }
        }
    }
}
