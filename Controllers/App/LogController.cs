using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using GsHoangAnh.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/log")]
    //[RsAuthorize(Caps = "Department.Manage")]

    public class LogController : BaseController
    {
        [HttpGet]
        //[GsAuthorize (Caps = "Log.Manage")]
        public async Task<IActionResult> GetList(DateTime date, LogObject logObject = LogObject.All,
            LogType logType = LogType.All, string range = null, int creator = -1,
            int page = 1, int pagesize = 20, OrderBy orderBy = 0, string search = "")
        {

            var query = db.Logs.AsNoTracking();
            if (logObject != LogObject.All)
            {
                query = query.Where(item => item.Object == logObject);
            }
            if (logType != LogType.All)
            {
                query = query.Where(item => item.Action == logType);
            }
            if (creator > 0)
            {
                query = query.Where(item => item.UserId == creator);
            }
            if (!String.IsNullOrWhiteSpace(range))
            {
                var rangeArr = range.Split(new string[] { " - " }, StringSplitOptions.None);
                var from = Convert.ToDateTime(rangeArr.First().Trim());
                var to = Convert.ToDateTime(rangeArr.Last().Trim());

                query = query.Where(item => item.LogTime.Date <= to.Date && item.LogTime.Date >= from.Date);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(t => t.Content.Contains(search));
            }

            if (date.Year > 2020)
            {
                query = query.Where(t => t.LogTime.Date == date.Date);
            }

            var total = await query.CountAsync();
            if (orderBy == OrderBy.DESC)
            {
                query = query.OrderByDescending(item => item.Id).Skip((page - 1) * pagesize).Take(pagesize);
            }
            else
            {
                query = query.OrderBy(item => item.Id).Skip((page - 1) * pagesize).Take(pagesize);
            }

            var list = await FormatLog(query).ToListAsync();
            return Ok(new
            {
                date = date,
                total = total,
                items = list,

            });
        }

        [HttpGet("historyLogin")]
        //[GsAuthorize (Caps = "Log.HistoryLogin")]
        public async Task<IActionResult> GetHistoryLogin(LogObject logObject = LogObject.All,
            LogType logType = LogType.All, string range = null, int creator = -1, OrderBy orderBy = 0)
        {
            var query = db.Logs.AsNoTracking().Where(item => item.Object == LogObject.User);

            if (logType != LogType.All)
            {
                query = query.Where(item => (item.Action == LogType.Login || item.Action == LogType.Logout));
            }
            if (creator > 0)
            {
                query = query.Where(item => item.UserId == creator);
            }
            var months = new List<LogMonthHistory>();
            DateTime fromDate = new DateTime();
            DateTime toDate = new DateTime();
            if (!String.IsNullOrWhiteSpace(range))
            {
                var rangeArr = range.Split(new string[] { " - " }, StringSplitOptions.None);
                var from = Convert.ToDateTime(rangeArr.First().Trim());
                var to = Convert.ToDateTime(rangeArr.Last().Trim());
                fromDate = from;
                toDate = to;
                query = query.Where(item => from.Date <= item.LogTime.Date && item.LogTime.Date <= to.Date);
                //lọc theo tháng trong năm

                for (int i = 1; i <= 12; i++)
                {
                    var histories = query.Where(t => t.LogTime.Month == i && t.LogTime.Year == from.Year);
                    months.Add(new LogMonthHistory
                    {
                        Value = histories.Count(),
                        Month = i,
                        Year = from.Year,
                        Time = string.Format("{0}-{1}", i, from.Year),
                        Logs = histories.Any() ? histories.ToList() : (new List<Log>())
                    });
                }
            }
            var total = await query.CountAsync();
            if (orderBy == OrderBy.DESC)
            {
                query = query.OrderByDescending(item => item.Id);
            }
            else
            {
                query = query.OrderBy(item => item.Id);
            }

            var list = await FormatLog(query).ToListAsync();
            return Ok(new
            {
                items = list,
                months = months,
                total = total,
                fromDate = fromDate,
                toDate = toDate
            });

        }
    }

}