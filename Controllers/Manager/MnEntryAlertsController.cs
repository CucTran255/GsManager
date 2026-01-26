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
using Microsoft.EntityFrameworkCore.Internal;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class MnEntryAlertsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string psdat = "", string flag = "")
        {
            try
            {
                var query = db.MnEntryAlerts.Where(t => (string.IsNullOrWhiteSpace(search)
                || t.EMPID.Contains(search.ToUpper()) || t.CO.Contains(search.ToUpper()) || t.DP.Contains(search) || t.FLAG.Contains(search)
                                 || t.CONT1.Contains(search) || t.CONT2.Contains(search) || t.CONT3.Contains(search) || t.CONT4.Contains(search) || t.CONT5.Contains(search))
                                // && (string.IsNullOrWhiteSpace(departCode) || t.DepartCostBearing == departCode || t.DepartShipping == departCode)
                                ).AsNoTracking();
                if (!string.IsNullOrWhiteSpace(flag))
                {
                    query = query.Where(t => t.FLAG == flag);
                }

                if (!string.IsNullOrWhiteSpace(psdat))
                {
                    query = query.Where(t => psdat == t.PSDAT);
                }
                //#Total
                var total = await query.CountAsync();
                query = query.OrderByDescending(t => t.PSDAT);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatMnEntryAlert(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, psdat, flag);
                }

                return Ok(new
                {
                    total = total,
                    items = list,
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    message = ex.Message,
                    ex = ex
                });
            }
        }
    }

}