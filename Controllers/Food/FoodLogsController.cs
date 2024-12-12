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
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class FoodLogsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                var query = db.FoodLogs.Where(t => (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search) || t.FoodOrderCode.Contains(search)
                || t.UserNameManager.Contains(search) || t.UserNameFood.Contains(search)|| t.Content.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodLog(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search);
                }
                return Ok(
                    new
                    {
                        total = total,
                        items = list,
                    }
                );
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

        [HttpGet("{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var query = db.FoodLogs.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatFoodLog(query).ToListAsync()).FirstOrDefault());
                }
                return Error("Not found");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] FoodLog model)
        {
            try
            {
                

                // //throw new Exception();
                // db.FoodLogs.Add(new FoodLog
                // {
                //     Code = model.Code,
                //     NameVi = model.NameVi,
                //     NameTw = model.NameTw,
                //     Description = model.Description,
                //     Status = Status.Active
                // });
                // await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] FoodLog model)
        {
            try
            {
                var found = db.FoodLogs.FirstOrDefault(t=>t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;
                    found.FoodOrderCode = model.FoodOrderCode;
                    found.UserNameManager = model.UserNameManager;

                    found.UserNameFood = model.UserNameFood;
                    found.Content = model.Content;
                    found.CreateDate = model.CreateDate;
                    await db.SaveChangesAsync();
                    return Success();
                }
                else
                {
                    return Error("Not found!");
                }
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = db.FoodLogs.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    db.FoodLogs.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

    }
}