using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GsHoangAnh.Api.Hubs
{
    //[GsAuthorize]
    public class MessageHub : Hub
    {
        public static string GetGroupName(string host, string username)
        {
            return host + ":" + username;
        }

        private string GetGroupName(string host)
        {
            return host + ":" + Context.User.GetUserName();
        }

        // public async Task Join(string host)
        // {
        //     await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(host));
        // }

        // public async Task Ping(string message, string host)
        // {
        //     await Clients.Group(GetGroupName(host)).SendAsync("Pong", new
        //     {
        //         message = message,
        //         userName = Context.User.GetUserName()
        //     });
        // }

        public async Task Join(string groupName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        }

        public async Task Ping(string message, string groupName)
        {
            var user = Context.User?.GetUserName() ?? "UnknownUser";

            await Clients.Group(groupName).SendAsync("Pong", new
            {
                message = message,
                userName = user
            });
        }

        public override async Task OnConnectedAsync()
        {
            var username = Context.User.GetUserName();
            await Clients.All.SendAsync("userStatus", new { user = username, status = "online" });
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception ex)
        {
            var username = Context.User.GetUserName();
            await Clients.All.SendAsync("userStatus", new { user = username, status = "offline" });
            await base.OnDisconnectedAsync(ex);
        }

        // Hàm gửi tin nhắn trực tiếp tới user đích
        public async Task SendMessageToUser(string message, string toUser)
        {
            var fromUser = Context.User.Identity.Name;

            // Gửi tin nhắn cho người nhận
            await Clients.User(toUser).SendAsync("ReceiveMessage", new
            {
                message = message,
                fromUser = fromUser
            });

            // Gửi lại cho chính người gửi (để hiển thị)
            await Clients.User(fromUser).SendAsync("ReceiveMessage", new
            {
                message = message,
                fromUser = fromUser
            });
        }

    }


}