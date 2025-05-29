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
    public class FoodsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "", string supplierCode = "")
        {
            try
            {
                var query = db.Foods.Include(c => c.FoodSupplier).Where(t => t.Status == Status.Active
                && (((string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") && (string.IsNullOrWhiteSpace(t.SupplierCode) || t.SupplierCode == "EE"))
                || t.SupplierCode == supplierCode)
                && (string.IsNullOrWhiteSpace(search) || t.NameVi.Contains(search)
                || t.NameTw.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Id);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFood(query).ToListAsync();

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

        [HttpGet("{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var query = db.Foods.Where(t => t.Id == id);
                if (query.Any())
                {
                    var list = await FormatFood(query).ToListAsync();
                    return Ok(list.FirstOrDefault());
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
        public async Task<IActionResult> Create(FoodBody model)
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

                if (model.Quantity <= 0)
                {
                    return Error("Chưa nhập số lượng mặc định");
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
                db.Foods.Add(new Food
                {
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    Unit = model.Unit,
                    Price = model.Price,
                    Image = model.Image,
                    Quantity = model.Quantity,
                    Description = model.Description,
                    Status = Status.Active,
                    SupplierCode = model.SupplierCode,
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

        //
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Food model)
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
                var found = await db.Foods.FindAsync(id);

                if (found != null)
                {
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;
                    found.Price = model.Price;
                    //found.Image = model.Image;
                    found.Unit = model.Unit;
                    found.Quantity = model.Quantity;
                    found.Description = model.Description;
                    found.Status = model.Status;
                    //
                    //found.SupplierCode = model.SupplierCode;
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
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = await db.Foods.FindAsync(id);
                if (found != null)
                {
                    //delete image when error
                    if (!string.IsNullOrWhiteSpace(found.Image))
                    {
                        uploadService.DeleteFileByUrl(found.Image);
                    }
                    db.Foods.Remove(found);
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

        /// <summary>
        /// Hàm này dùng để xóa toàn bộ dữ liệu cũ (chỉ giữ lại 3 tháng gần nhất)
        /// </summary>
        /// <param name="thanDate">tính từ quá khứ đến ngày được nhập</param>
        /// <param name="caps">khóa bảo mật</param>
        /// <param name="isDelete">false = thống kê dữ liệu sẽ xóa; true = xóa theo thống kê</param>
        /// <returns></returns>
        [HttpGet("remove")]
        public async Task<IActionResult> DeleteOrdersBeforeDate(DateTime thanDate, string caps, bool isDelete = false)
        {
            try
            {
                if (caps != "gs0")
                {
                    return Error("Chức năng có sử dụng khóa bảo mật");
                }

                // Kiểm tra nếu thanDate nằm trong vòng 3 tháng gần đây
                if (thanDate >= DateTime.Today.AddMonths(-2))
                {
                    return Error("Không được xóa dữ liệu trong vòng ba tháng gần đây.");
                }

                var query = await db.FoodOrders.Include(c => c.Details)
                                    .Where(t => t.OrderDate < thanDate)
                                    .AsNoTracking()
                                    .ToListAsync();

                if (query.Any())
                {
                    var details = query.SelectMany(t => t.Details).ToList();
                    if (isDelete)
                    {
                        db.FoodOrderDetails.RemoveRange(details);
                        db.FoodOrders.RemoveRange(query);
                        // await db.SaveChangesAsync();
                    }
                    return Ok(new
                    {
                        TotalOrder = query.Count,
                        TotalDetail = details.Count(),
                        Removed = isDelete,
                        OrderOld = query[0],
                        OrderNew = query[query.Count - 1]
                    });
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