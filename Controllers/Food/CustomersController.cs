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
    public class CustomersController : BaseController
    {
        // Lấy đường dẫn hiện tại của ứng dụng
        string _currentDirectory = Directory.GetCurrentDirectory();
        string _defaultPath = "\\wwwroot\\sync\\";


        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "", string place = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
                var adminUser = CurrentUser.Roles.Any(t => t.RoleId == 2 || t.RoleId == 8);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminUser))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }

                var query = db.Customers.Include(t => t.Place).Where(t => t.Status == Status.Active).AsNoTracking();

                //#Total
                var total = await query.CountAsync();
                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.UserName.Contains(search) || t.PlaceCode.Contains(search) || t.PlaceCodeDefault.Contains(search)
                                || t.PhoneCompany.Contains(search) || t.PhoneMobile.Contains(search)
                                || t.Place.NameVi.Contains(search) || t.Place.NameTw.Contains(search))
                                && (string.IsNullOrWhiteSpace(place) || t.PlaceCode == place));

                query = query.OrderBy(t => t.JoinDate);

                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatCustomerAsync(query);
                // var total = FormatSQLUserCustomer((page - 1) * pageSize, pageSize, "", "").Count();
                // var list = FormatSQLUserCustomer((page - 1) * pageSize, pageSize, search, place);

                if (page > 1 && list.Count() == 0)
                {
                    return await GetList(page - 1, pageSize, search, place);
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

        [HttpGet("{username}")]
        public async Task<IActionResult> Detail(string username)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if (!(admin || adminDepart))
                // {
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                var query = db.Customers.Where(t => t.UserName == username.Trim().ToUpper()).AsNoTracking();
                if (query.Any())
                {
                    var list = await FormatCustomerAsync(query);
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

        [HttpGet("current")]
        public async Task<IActionResult> DetailCurrent()
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if (!(admin || adminDepart))
                // {
                //     return Error("Bạn không có quyền thực hiện!");
                // }

                var query = db.Customers.Where(t => t.UserName == CurrentUserName).AsNoTracking();
                if (query.Any())
                {
                    var list = await FormatCustomerAsync(query);
                    if (list.Any())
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
        public async Task<IActionResult> Create([FromBody] Customer model)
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

                var user = db.Users.Where(t => t.UserName == model.UserName.Trim().ToUpper()).FirstOrDefault();
                if (user == null)
                {
                    return Error("Không tìm thấy VNW này trong hệ thống");
                }

                var found = db.Customers.Where(t => t.UserName == model.UserName.Trim().ToUpper()).FirstOrDefault();

                if (found != null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "Khách hàng này đã có rồi"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "VNW/C chưa được nhập"
                    });
                }
                model.UserName = model.UserName.Trim().ToUpper();

                if ((model.UserName.Substring(0, 3) == "VNW" && model.UserName.Length != 10) || (model.UserName.Substring(0, 1) == "C" && model.UserName.Length != 6))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "VNW phải đúng 10 ký tự, mã nhà thầu C có 5 ký tự"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.PlaceCode))
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Mã địa điểm chưa được nhập"
                    });
                }

                var place = await db.Places.FirstOrDefaultAsync(t => t.Code == model.PlaceCode);
                if (place == null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Địa điểm bạn chọn không tồn tại trong hệ thống"
                    });
                }

                //throw new Exception();
                db.Customers.Add(new Customer
                {
                    UserName = model.UserName,
                    PlaceCode = model.PlaceCode,
                    PlaceCodeDefault = model.PlaceCodeDefault,
                    PhoneCompany = model.PhoneCompany,
                    PhoneMobile = model.PhoneMobile,
                    //
                    JoinDate = DateTime.Now,
                    ActiveDate = DateTime.Now,
                    Status = Status.Active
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
        [HttpPut("{username}")]
        public async Task<IActionResult> Update(string username, [FromBody] Customer model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 2 || t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }
                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "VNW/C chưa được nhập"
                    });
                }
                model.UserName = model.UserName.Trim().ToUpper();

                if (model.UserName.Substring(0, 3) == "VNW" && model.UserName.Length != 10 || model.UserName.Substring(0, 1) == "C" && model.UserName.Length != 6)
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "VNW phải đúng 10 ký tự, mã nhà thầu C có 5 ký tự"
                    });
                }
                if (string.IsNullOrWhiteSpace(model.PlaceCode))
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Mã địa điểm chưa được nhập"
                    });
                }

                var place = await db.Places.FirstOrDefaultAsync(t => t.Code == model.PlaceCode);
                if (place == null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "PlaceCode",
                        message = "Địa điểm bạn chọn không tồn tại trong hệ thống"
                    });
                }

                var found = db.Customers.Where(t => t.UserName == username.Trim().ToUpper()).FirstOrDefault();

                if (found != null)
                {
                    //UserName = model.UserName;
                    if (!string.IsNullOrWhiteSpace(model.PlaceCode))
                        found.PlaceCode = model.PlaceCode;
                    if (!string.IsNullOrWhiteSpace(model.PhoneCompany))
                        found.PhoneCompany = model.PhoneCompany;
                    if (!string.IsNullOrWhiteSpace(model.PhoneMobile))
                        found.PhoneMobile = model.PhoneMobile;
                    if (!string.IsNullOrWhiteSpace(model.PlaceCodeDefault))
                        found.PlaceCodeDefault = model.PlaceCodeDefault;
                    //
                    if (admin || adminDepart)
                        found.Status = model.Status;
                    await db.SaveChangesAsync();

                }
                else
                {
                    db.Customers.Add(new Customer
                    {
                        UserName = model.UserName,
                        PlaceCode = model.PlaceCode,
                        PhoneCompany = model.PhoneCompany,
                        PhoneMobile = model.PhoneMobile,
                        //
                        JoinDate = DateTime.Now,
                        ActiveDate = DateTime.Now,
                        Status = Status.Active
                    });
                    await db.SaveChangesAsync();
                }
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

        [HttpPut("autoUpdate")]
        public async Task<IActionResult> UpdateInfoAutomation([FromBody] Customer model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CurrentUserName))
                {
                    return Error("UserName invalid");
                }
                var found = db.Customers.Where(t => t.UserName == CurrentUserName).FirstOrDefault();

                if (found != null)
                {
                    //UserName = model.UserName;
                    if (!string.IsNullOrWhiteSpace(model.PlaceCode))
                        found.PlaceCode = model.PlaceCode;
                    if (!string.IsNullOrWhiteSpace(model.PhoneCompany))
                        found.PhoneCompany = model.PhoneCompany;
                    if (!string.IsNullOrWhiteSpace(model.PhoneMobile))
                        found.PhoneMobile = model.PhoneMobile;
                    if (!string.IsNullOrWhiteSpace(model.PlaceCodeDefault))
                        found.PlaceCodeDefault = model.PlaceCodeDefault;

                    await db.SaveChangesAsync();

                }
                else
                {
                    db.Customers.Add(new Customer
                    {
                        UserName = CurrentUserName,
                        PlaceCode = model.PlaceCode,
                        PhoneCompany = model.PhoneCompany,
                        PhoneMobile = model.PhoneMobile,
                        //
                        JoinDate = DateTime.Now,
                        ActiveDate = DateTime.Now,
                        Status = Status.Active
                    });
                    await db.SaveChangesAsync();
                }
                return Ok(new
                {
                    item = model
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

        [HttpDelete("{username}")]
        public async Task<IActionResult> Delete(string username)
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
                var userName = CurrentUserName; //null or UserName
                var found = db.Customers.Where(t => t.UserName == username.Trim().ToUpper()).FirstOrDefault();
                if (found != null && !string.IsNullOrWhiteSpace(userName))
                {
                    db.Customers.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found or not allow! (check token)");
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

        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { message = "No file provided." });
                }
                string fullPath = _currentDirectory + _defaultPath;
                // Đảm bảo thư mục lưu trữ tồn tại
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }

                // Tên tệp cố định là "UserErp.xlsx"
                var fileName = "UserErp.xlsx";
                var filePath = Path.Combine(fullPath, fileName);

                // Lưu tệp vào ổ đĩa, ghi đè nếu tồn tại
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                using (var workbook = new XLWorkbook(filePath))
                {
                    var worksheet = workbook.Worksheet(1); // Lấy sheet đầu tiên
                    var rows = worksheet.RangeUsed().RowsUsed(); // Lấy tất cả các hàng đã sử dụng trong sheet
                    return Ok(new
                    {
                        Message = rows.Count() > 1 ? "Hệ thống đã sẵn sàng đồng bộ file" : "Không có dữ liệu để đồng bộ",
                        Total = rows.Count() - 1
                    });
                }

                //return Ok(new { message = "File uploaded successfully.", filePath });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while uploading the file.", detail = ex.Message });
            }
        }

        [HttpPost("syncCustomers")]
        public async Task<IActionResult> SyncFoodCustomer()
        {
            try
            {
                string fullPath = _currentDirectory + _defaultPath;
                string filePath = Path.Combine(fullPath, "UserErp.xlsx");

                var users = ReadExcelFile(filePath);
                int countRows = users.Count();
                int countSuccess = 0;
                int countError = 0;

                foreach (var user in users)
                {
                    try
                    {
                        var foundUser = await userManager.FindByNameAsync(user.UserName);
                        if (!string.IsNullOrWhiteSpace(user.FullName))
                            foundUser.FullName = user.FullName;
                        if (!string.IsNullOrWhiteSpace(user.CardNo))
                            foundUser.CardNo = user.CardNo;
                        foundUser.CardChanged = user.CardChanged;

                        // if (!string.IsNullOrWhiteSpace(user.FullName))
                        //     foundUser.FullNameVi = user.FullName;
                        await userManager.UpdateAsync(foundUser);
                        countSuccess += 1;
                    }
                    catch
                    {
                        countError += 1;
                    }
                }
                return Ok(new
                {
                    Message = "Cập nhật Thành công",
                    Total = countRows,
                    Success = countSuccess,
                    Error = countError
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    message = ex.Message.Contains("is not supported") ? "Chỉ hỗ trợ đồng bộ file có định dạng 'xlsx'" : ex.Message.Contains("not be found") ? "File tải lên không thể đọc được, kiểm tra lại định dạng xlsx" : "Có lỗi trong quá trình đồng bộ",
                    detail = ex
                });
            }
        }

        public List<BodyERPCustomer> ReadExcelFile(string filePath, bool hasSaveDb = false)
        {
            var users = new List<BodyERPCustomer>();

            using (var workbook = new XLWorkbook(filePath))
            {
                var worksheet = workbook.Worksheet(1); // Lấy sheet đầu tiên
                var rows = worksheet.RangeUsed().RowsUsed(); // Lấy tất cả các hàng đã sử dụng trong sheet

                // Giả sử hàng đầu tiên là tiêu đề
                foreach (var row in rows.Skip(1))
                {
                    var user = new BodyERPCustomer
                    {
                        FullName = row.Cell(1).GetString(),
                        UserName = row.Cell(2).GetString(),
                        CardChanged = Int32.Parse(row.Cell(3).GetString()),
                        CardNo = row.Cell(4).GetString(),

                        // UserName = row.Cell(2).GetString(),
                        // FullName = row.Cell(4).GetString(),
                    };
                    users.Add(user);
                }
            }

            return users;
        }


    }
}