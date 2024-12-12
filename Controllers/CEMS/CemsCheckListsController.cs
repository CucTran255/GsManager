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
    public class CemsCheckListsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                var query = db.CemsCheckLists.Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatCemsCheckList(query).ToListAsync();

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
                var query = db.CemsCheckLists.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatCemsCheckList(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> Create([FromBody] CemsCheckList model)
        {
            try
            {
                string code = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                db.CemsCheckLists.Add(new CemsCheckList
                {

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
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] CemsCheckListBody model)
        {
            try
            {
                ///
                //LinkImage = cập nhật hình ảnh
                //LinkImageRemove = xóa hình ảnh

                var found = await db.CemsCheckLists.FindAsync(code);

                if (found != null)
                {
                    if (!string.IsNullOrWhiteSpace(model.LinkImage) || !string.IsNullOrWhiteSpace(model.LinkImageRemove))
                    {
                        found.Images = model.Images;
                    }
                    else
                    {
                        //found.Order = model.Order;
                        //found.CemsCheckCode = model.CemsCheckCode;
                        //
                        found.CemsType = model.CemsType;
                        found.Reason = model.Reason;
                        found.ProblemSolve = model.ProblemSolve;
                        found.Note = model.Note;
                        //found.Images = model.Images;
                        //
                        // found.ParentCode = model.ParentCode;
                        // found.ChildrenCode = model.ChildrenCode;
                    }

                    await db.SaveChangesAsync();
                    if (!string.IsNullOrWhiteSpace(model.LinkImageRemove))
                    {
                        uploadService.DeleteFileByUrl(model.LinkImageRemove);
                    }
                    //
                    var query = db.CemsCheckLists.Where(t => t.Code == code).AsNoTracking();
                    if (query.Any())
                    {
                        return Ok(new
                        {
                            item = (await FormatCemsCheckList(query).ToListAsync()).FirstOrDefault(),
                            model = model
                        });
                    }
                    return Error("Not found");
                }
                else
                {
                    //delete image when error
                    if (!string.IsNullOrWhiteSpace(model.LinkImage))
                    {
                        uploadService.DeleteFileByUrl(model.LinkImage);
                    }
                    return Error("Not found!");
                }
            }
            catch (Exception ex)
            {
                //delete image when error
                if (!string.IsNullOrWhiteSpace(model.LinkImage))
                {
                    uploadService.DeleteFileByUrl(model.LinkImage);
                }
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
                var found = await db.CemsCheckLists.FindAsync(id);
                if (found != null)
                {
                    var listImages = found.Images;
                    //
                    db.CemsCheckLists.Remove(found);
                    await db.SaveChangesAsync();
                    //remove images                    
                    if (!string.IsNullOrWhiteSpace(listImages))
                        await uploadService.DeleteFileByUrlRange(listImages.Split(";").ToList());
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