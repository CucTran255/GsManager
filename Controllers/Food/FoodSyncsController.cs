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
    public class FoodSyncsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150,
        string search = "", DateTime? logTime = null, string flag = "", bool cardNoNull = false, string ctrlNo = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.FoodSyncs.Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.CardNo.Contains(search) || t.PsnName.Contains(search)
                || t.CtrlNo.Contains(search)
                || t.CtrlName.Contains(search))).AsNoTracking();
                if (string.IsNullOrWhiteSpace(ctrlNo) && ctrlNo.Length > 0)
                {
                    query = query.Where(t => t.CtrlNo == ctrlNo);
                }
                if (string.IsNullOrWhiteSpace(flag) && flag.Length > 0)
                {
                    query = query.Where(t => t.Flag == flag);
                }
                if (logTime.HasValue)
                {
                    //var nowDate = DateTime.Now;
                    query = query.Where(t => logTime.Value.Date.CompareTo(t.LogTime.Date) == 0);
                }
                if (cardNoNull)
                {
                    query = query.Where(t => t.CardNo == null);
                }
                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.LogTime);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodSync(query).ToListAsync();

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

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] FoodSync model)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                if (string.IsNullOrWhiteSpace(model.CardNo))
                {
                    return Error(new
                    {
                        error = true,
                        field = "CardNo",
                        message = "Cần nhập mã CardNo"
                    });
                }

                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "Chưa có thông tin VNW"
                    });
                }
                //var found = await db.FoodSyncs.FirstOrDefaultAsync(t => model.LogTime.Date.CompareTo(t.LogTime.Date) == 0 && t.UserName == model.UserName);
                var logTime = model.LogTime;
                var start = logTime.AddSeconds(-logTime.Second).AddMilliseconds(-logTime.Millisecond);
                var end = start.AddMinutes(1);
                var found = await db.FoodSyncs
                    .FirstOrDefaultAsync(t =>
                        t.UserName == model.UserName && t.CardNo == "NO" &&
                        t.LogTime >= start && t.LogTime < end);


                if (found != null)
                {
                    // Xoá bản ghi cũ
                    db.FoodSyncs.Remove(found);
                    await db.SaveChangesAsync(); // Phải SaveChanges trước khi thêm bản mới

                    // Tạo bản ghi mới với CardNo mới
                    var newEntity = new FoodSync
                    {
                        CardNo = model.CardNo,
                        UserName = found.UserName,
                        LogTime = found.LogTime,
                        //
                        PsnName = found.PsnName,
                        CtrlNo = found.CtrlNo,
                        CtrlName = found.CtrlName,
                        Other = found.Other,
                        DateCreated = DateTime.Now,
                        Flag = "N", // Cập nhật giá trị Flag nếu cần
                        TransferTime = DateTime.Now
                    };

                    db.FoodSyncs.Add(newEntity);

                    // Cập nhật CardNo trong bảng User
                    var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == model.UserName);
                    if (user != null)
                    {
                        user.CardNo = model.CardNo;
                    }

                    await db.SaveChangesAsync();
                    return Success();
                }
                else
                {
                    return Error(new
                    {
                        Message = "Not found!",
                        model = model
                    });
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

        [HttpDelete]
        public async Task<IActionResult> Delete(DateTime logTime, string cardNo)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                var user = CurrentUser; //null or UserName
                var found = await db.FoodSyncs.FirstOrDefaultAsync(t => logTime.Date.CompareTo(t.LogTime.Date) == 0 && t.CardNo == cardNo);
                if (found != null)
                {
                    if (!admin)
                    {
                        return Error("Bạn không có quyền để xóa");
                    }
                    db.FoodSyncs.Remove(found);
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