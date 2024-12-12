using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/departs")]
    [ApiController]
    public class ManagerDepartmentsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 100, string search = "", bool sort = true)
        {
            try
            {
                //#Init
                var query = db.ManagerDepartments.Where(t => t.Status == Status.Active
                && (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search) || t.NameVi.Contains(search) || t.NameTw.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();
                if (sort)
                    query = query.OrderBy(t => t.Order);
                else query = query.OrderByDescending(t => t.Order);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerDepartment(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, sort);
                }

                return Ok(
                    new
                    {
                        total = total,
                        items = list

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


        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ManagerDepartment model)
        {
            try
            {
                var found = await db.ManagerDepartments.FirstOrDefaultAsync(t => t.Code == model.Code);
                if (found != null)
                {
                    return Error("Bộ phận này đã có 該代碼已存在於系統中");
                }
                db.ManagerDepartments.Add(new ManagerDepartment
                {
                    Code = model.Code,                    
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    //
                    Order = db.ManagerDepartments.Count(),
                    Status = Status.Active
                });
                await db.SaveChangesAsync();
                return Success();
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
        //
        [HttpPut("{code}")]
        //[GsAuthorize(Caps = "PositionDetail.Edit")]
        public async Task<IActionResult> Update(string code, [FromBody] ManagerDepartment model)
        {
            try
            {
                var found = await db.ManagerDepartments.FirstOrDefaultAsync(t => t.Code == code);
                if (found != null)
                {
                    found.Order = model.Order;
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;
                    found.Status = model.Status;
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found");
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
        //
        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            var found = await db.ManagerDepartments.FindAsync(code);
            if (found != null)
            {
                //db.ManagerDepartments.Remove(found);
                found.Status = Status.Inactive;
                await db.SaveChangesAsync();
                return Success();
            }
            return Error("Not found!");
        }



    }
}
