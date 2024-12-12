using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace GsHoangAnh.Api.Services.Helpers
{
    public class LogHelper
    {
        ApplicationDbContext db;

        public LogHelper(ApplicationDbContext db)
        {
            this.db = db;
        }

        public async Task AddLogRangeAsync(List<Log> logs)
        {
            await db.Logs.AddRangeAsync(logs);
            await db.SaveChangesAsync();
        }

        public async Task AddLogAsync(Log logs)
        {
            await db.Logs.AddAsync(logs);
            await db.SaveChangesAsync();
        }

        public async Task AddLogAsync(int userId, int objectId, LogObject objectType, LogType action, string content, bool isError = false)
        {
            await db.Logs.AddAsync(new Log
            {
                LogTime = DateTime.Now,
                ObjectId = objectId,
                Object = objectType,
                Action = action,
                Content = content,
                UserId = userId,
                IsError = isError
            });

            await db.SaveChangesAsync();
        }

        public async Task AddLogAsync(int userId, int objectId, string objectCode, LogObject objectType, LogType action, string content, bool isError = false)
        {
            try
            {
                await db.Logs.AddAsync(new Log
                {
                    LogTime = DateTime.Now,
                    ObjectId = objectId,
                    ObjectCode = objectCode,
                    Object = objectType,
                    Action = action,
                    Content = content,
                    UserId = userId,
                    IsError = isError
                });

                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {

            }
        }

        public async Task FoodAddLogAsync(FoodLog logs)
        {
            await db.FoodLogs.AddAsync(logs);
            await db.SaveChangesAsync();
        }

    }
}