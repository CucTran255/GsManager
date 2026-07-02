//FoodPartyMenus
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/partyMenus")]
    public class FoodPartyMenusController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50, string search = "", int foodPartyId = 0)
        {
            try
            {
                var query = db.FoodPartyMenus
                              .Where(t =>
                              (string.IsNullOrWhiteSpace(search) || t.NameVi.Contains(search))
                              &&(foodPartyId == 0 || t.FoodPartyId == foodPartyId))
                              .AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.SortOrder)
                                     .Skip((page - 1) * pageSize)
                                     .Take(pageSize);
                var list = await FormatFoodPartyMenu(query).ToListAsync();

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
                return Error(new { ex.Message, ex });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var found = await db.FoodPartyMenus.FindAsync(id);
                if (found == null) return Error("Not found!");
                return Ok(found);
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }


        [HttpPost]
        public async Task<IActionResult> Create(FoodPartyBody model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                if (string.IsNullOrWhiteSpace(model.NameVi))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameVi",
                        message = "Tên món ăn chưa được nhập (tên Tiếng Việt)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.NameTw))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameTw",
                        message = "Tên món ăn chưa được nhập (tên Tiếng Đài)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.GroupCode))
                {
                    return Error(new
                    {
                        error = true,
                        field = "GroupCode",
                        message = "Chưa chọn thực đơn"
                    });
                }

                var foundParty = db.FoodParties.Find(model.FoodPartyId);
                if (foundParty == null)
                {
                    return Error("Chưa chọn loại tiệc");
                }
                var groupCodes = foundParty.GroupCode.Split(';');
                if (!groupCodes.Contains(model.GroupCode))
                {
                    return Error("Mã thực đơn không tồn tại");
                }

                //upload image
                try
                {
                    var at = await uploadService.UploadFileAsync(new UploadBody
                    {
                        File = model.File,
                        Path = model.Path,
                        ChangeNameTo = DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss"),
                        ImageWidth = model.ImageWidth,
                        ImageHeight = model.ImageHeight,
                        //ChangeNameTo = ConvertToUnSignVietNam(model.NameVi),
                        InsertDb = false,
                        CreateThumbnail = false,

                    });
                    model.Image = at.Url;
                }
                catch (Exception e)
                {
                    return Error(new
                    {
                        Field = "Image",
                        Message = "Upload file image is error",
                        Detail = e
                    });
                }
                //throw new Exception();
                db.FoodPartyMenus.Add(new FoodPartyMenu
                {
                    FoodPartyId = model.FoodPartyId,
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    SortOrder = model.SortOrder,
                    Image = model.Image, //AT
                    GroupCode = model.GroupCode,
                    Status = "1"
                });
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                //delete image when error
                if (!string.IsNullOrWhiteSpace(model.Image))
                {
                    uploadService.DeleteFileByUrl(model.Image);
                }

                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] FoodPartyMenu model)
        {
            try
            {
                var found = await db.FoodPartyMenus.FindAsync(id);
                if (found == null) return Error("Not found!");

                found.FoodPartyId = model.FoodPartyId;
                found.NameVi = model.NameVi;
                found.NameTw = model.NameTw;
                found.SortOrder = model.SortOrder;
                found.GroupCode = model.GroupCode;
                found.Status = model.Status;

                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { ex.Message, ex });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = await db.FoodPartyMenus.FindAsync(id);
                if (found != null)
                {
                    //delete image when error
                    if (!string.IsNullOrWhiteSpace(found.Image))
                    {
                        uploadService.DeleteFileByUrl(found.Image);
                    }
                    db.FoodPartyMenus.Remove(found);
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
