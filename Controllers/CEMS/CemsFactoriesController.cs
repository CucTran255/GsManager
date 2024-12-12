using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.IO;
using System.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class CemsFactoriesController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
        {
            try
            {
                //var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                //var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.CemsFactories.Include(t => t.Parent).Include(t => t.Childs).Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                || t.NameVi.Contains(search) || t.NameTw.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderBy(t => t.Code);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatCemsFactory(query).ToListAsync();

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
                var query = db.CemsFactories.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatCemsFactory(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> Create([FromBody] CemsFactory model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.NameVi))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameVi",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Việt)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.NameTw))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameTw",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Đài)"
                    });
                }

                //throw new Exception();
                db.CemsFactories.Add(new CemsFactory
                {
                    Code = model.Code,
                    NameVi = model.NameVi,
                    NameTw = model.NameTw,
                    ParentCode = model.ParentCode,
                    Order = model.Order,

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
        public async Task<IActionResult> Update(string code, [FromBody] CemsFactory model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.NameVi))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameVi",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Việt)"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.NameTw))
                {
                    return Error(new
                    {
                        error = true,
                        field = "NameTw",
                        message = "Tên địa điểm chưa được nhập (tên Tiếng Đài)"
                    });
                }
                var found = db.CemsFactories.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;
                    found.NameVi = model.NameVi;
                    found.NameTw = model.NameTw;

                    found.ParentCode = model.ParentCode;
                    found.Order = model.Order;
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
                var found = db.CemsFactories.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    db.CemsFactories.Remove(found);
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

        [HttpGet("yourManagers")]
        public async Task<IActionResult> GetYourUser(int page = 1, int pageSize = 60, string code = "")
        {
            try
            {
                return Ok(new
                {
                    items = FormatSQLCemsFactoryUsers(page - 1, pageSize, code).ToList()
                });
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

        [HttpPut("autoUpdate/{code}")]
        public async Task<IActionResult> UpdateAuto(string code, [FromBody] CemsFactoryUserBody model)
        {
            try
            {
                if (!model.IsDirect.HasValue)
                {
                    return Error("Không xác định được cấp bậc của chủ quản");
                }
                if ((!string.IsNullOrWhiteSpace(model.UserNameUpdate)) && (!db.Users.Any(t => t.UserName == model.UserNameUpdate)))
                {
                    return Error("VNW không tồn tại trong hệ thống\nVNW不存在於系統中");
                }
                var found = await db.CemsFactories.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    if (model.IsDirect.Value)
                    {
                        if (!string.IsNullOrWhiteSpace(model.UserNameUpdate))
                        {
                            if ((!string.IsNullOrWhiteSpace(found.Directs)) && found.Directs.Contains(model.UserNameUpdate))
                            {
                                return Error("VNW này đã tồn tại\nVNW已經在您的清單中");
                            }

                            // Kiểm tra nếu 'Directs' là null hoặc rỗng trước khi nối thêm
                            var temps = string.IsNullOrEmpty(found.Directs)
                                        ? model.UserNameUpdate
                                        : model.UserNameUpdate + ";" + found.Directs;

                            var items = temps.Split(';')
                                             .Select(x => x.Trim()) // Đảm bảo không có khoảng trắng thừa
                                             .Distinct(); // Loại bỏ các phần tử trùng lặp

                            found.Directs = string.Join(";", items); // Dùng string.Join để nối lại các phần tử
                        }
                        else if (!string.IsNullOrWhiteSpace(model.UserNameRemove))
                        {
                            if (found.Directs == model.UserNameRemove)
                            {
                                found.Directs = "";
                            }
                            else
                            {
                                // Tách found.Directs thành mảng, loại bỏ phần tử trống và xóa UserName cần loại bỏ
                                var items = found.Directs.Split(';')
                                                         .Where(x => !string.IsNullOrEmpty(x)) // Loại bỏ phần tử trống
                                                         .Where(x => x != model.UserNameRemove) // Loại bỏ UserName cần xóa
                                                         .ToList();

                                // Kiểm tra nếu danh sách còn lại rỗng, gán giá trị mặc định (có thể để trống hoặc giữ nguyên)
                                found.Directs = items.Any()
                                               ? string.Join(";", items) // Nối lại các phần tử còn lại
                                               : found.Directs; // Nếu rỗng, giữ nguyên giá trị ban đầu
                            }
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(model.UserNameUpdate))
                        {
                            if ((!string.IsNullOrWhiteSpace(found.Chiefs)) && found.Chiefs.Contains(model.UserNameUpdate))
                            {
                                return Error("VNW này đã tồn tại\nVNW已經在您的清單中");
                            }

                            // Kiểm tra nếu 'Chiefs' là null hoặc rỗng trước khi nối thêm
                            var temps = string.IsNullOrEmpty(found.Chiefs)
                                        ? model.UserNameUpdate
                                        : model.UserNameUpdate + ";" + found.Chiefs;

                            var items = temps.Split(';')
                                             .Select(x => x.Trim()) // Đảm bảo không có khoảng trắng thừa
                                             .Distinct(); // Loại bỏ các phần tử trùng lặp

                            found.Chiefs = string.Join(";", items); // Dùng string.Join để nối lại các phần tử
                        }
                        else if (!string.IsNullOrWhiteSpace(model.UserNameRemove))
                        {
                            if (found.Chiefs == model.UserNameRemove)
                            {
                                found.Chiefs = "";
                            }
                            else
                            {
                                // Tách found.Chiefs thành mảng, loại bỏ phần tử trống và xóa UserName cần loại bỏ
                                var items = found.Chiefs.Split(';')
                                                         .Where(x => !string.IsNullOrEmpty(x)) // Loại bỏ phần tử trống
                                                         .Where(x => x != model.UserNameRemove) // Loại bỏ UserName cần xóa
                                                         .ToList();

                                // Kiểm tra nếu danh sách còn lại rỗng, gán giá trị mặc định (có thể để trống hoặc giữ nguyên)
                                found.Chiefs = items.Any()
                                               ? string.Join(";", items) // Nối lại các phần tử còn lại
                                               : found.Chiefs; // Nếu rỗng, giữ nguyên giá trị ban đầu
                            }
                        }
                    }

                    await db.SaveChangesAsync();
                    //return Success();
                    return Ok(new
                    {
                        found = found,
                        model = model,
                        items = FormatSQLCemsFactoryUsers(0, 100, code).ToList()
                    });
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

    }
}