using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GsHoangAnh.Api.Hubs
{
    [GsAuthorize]
    public class MessageHub : Hub
    {
        public static string GetGroupName(string host, string username)
        {
            return host + ":" + username;
        }

        private string GetGroupName(string host)
        {
            return host;// + ":" + Context.User.GetUserName();
        }

        public async Task Join(string host)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(host));
        }

        public async Task Ping(string message, string host)
        {
            await Clients.Group(GetGroupName(host)).SendAsync("Pong", new
            {
                message = message,
               // userName = Context.User.GetUserName()
            });
        }
    }

    //mapping
    // public class ConnectionMapping<T>
    // {
    //     private readonly Dictionary<T, HashSet<string>> _connections =
    //         new Dictionary<T, HashSet<string>>();

    //     public int Count
    //     {
    //         get
    //         {
    //             return _connections.Count;
    //         }
    //     }

    //     public void Add(T key, string connectionId)
    //     {
    //         lock (_connections)
    //         {
    //             HashSet<string> connections;
    //             if (!_connections.TryGetValue(key, out connections))
    //             {
    //                 connections = new HashSet<string>();
    //                 _connections.Add(key, connections);
    //             }

    //             lock (connections)
    //             {
    //                 connections.Add(connectionId);
    //             }
    //         }
    //     }

    //     public IEnumerable<string> GetConnections(T key)
    //     {
    //         HashSet<string> connections;
    //         if (_connections.TryGetValue(key, out connections))
    //         {
    //             return connections;
    //         }

    //         return Enumerable.Empty<string>();
    //     }

    //     public void Remove(T key, string connectionId)
    //     {
    //         lock (_connections)
    //         {
    //             HashSet<string> connections;
    //             if (!_connections.TryGetValue(key, out connections))
    //             {
    //                 return;
    //             }

    //             lock (connections)
    //             {
    //                 connections.Remove(connectionId);

    //                 if (connections.Count == 0)
    //                 {
    //                     _connections.Remove(key);
    //                 }
    //             }
    //         }
    //     }
    // }
}