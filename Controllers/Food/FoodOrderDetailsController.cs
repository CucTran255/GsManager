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
    public class FoodOrderDetailsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                var query = db.FoodOrderDetails.Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.OrderCode.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.FoodId);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodOrderDetail(query).ToListAsync();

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
        public async Task<IActionResult> Detail(string code, int foodId)
        {
            try
            {
                var query = db.FoodOrderDetails.Where(t => t.OrderCode == code && t.FoodId == foodId).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatFoodOrderDetail(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> Create([FromBody] FoodOrderDetail model)
        {
            try
            {
                string code = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                db.FoodOrderDetails.Add(new FoodOrderDetail
                {
                    FoodId = model.FoodId,
                    OrderCode = model.OrderCode,
                    Quantity = model.Quantity,
                    Unit = model.Unit,
                    Price = model.Price
                });
                await db.SaveChangesAsync();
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
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] FoodOrderDetail model)
        {
            try
            {
                var found = await db.FoodOrderDetails.FindAsync(id);
                var admin = User.IsInRole("Administrators");
                if (found != null && admin)
                {
                    found.FoodId = model.FoodId;
                    found.OrderCode = model.OrderCode;
                    found.Quantity = model.Quantity;
                    found.Unit = model.Unit;
                    found.Price = model.Price;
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

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                // var found = await db.FoodOrderDetails.FindAsync(id);
                // if (found != null)
                // {
                //     db.FoodOrderDetails.Remove(found);
                //     await db.SaveChangesAsync();
                //     return Success();
                // }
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