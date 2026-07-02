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
using System.Diagnostics;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class HrEdu10sController : BaseController
    {
        public List<string> _admins = new List<string> { "VNW0001248", "VNW0005272", "VNW0000014" };
        public List<string> _allows = new List<string> { "VNW0000029", "VNW0014837", "VNW0001814", "VNW0014502", "VNW0001857", "VNW0012055" };
        /// <summary>
        /// lấy danh sách các đơn của bộ phận và công ty
        /// </summary>
        /// <param name="page"></param>
        /// <param name="pageSize"></param>
        /// <param name="search"></param>
        /// <param name="createDate"></param>
        /// <param name="approved">0=tất cả, 1=đã ký, 2 chưa ký</param>
        /// <param name="creator">0=tất cả, 1=bộ phận, 2=công ty</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150, string search = "",
        DateTime? createDate = null, int approved = 0, int creator = 0, string departCode = "")
        {
            try
            {
                //var stopwatch = Stopwatch.StartNew(); // 👈 bắt đầu đo thời gian
                var currentUser = CurrentUser;

                var codeDepartBig = currentUser.DepartmentCode.Substring(0, 2) + "0"; // vd: "01" dành cho bộ phận
                var codeDepart = currentUser.DepartmentCode.Substring(0, 3); // vd: "01" dành cho tổ

                var query = db.HrEdu10s.Where(t => (t.Code.StartsWith("ALG-" + codeDepart)
                                             || t.Code.StartsWith("BLG-" + codeDepart)
                                             || t.Code.StartsWith("CLG-" + codeDepart)
                                             || t.Code.StartsWith("ALG-" + codeDepartBig)
                                             || t.Code.StartsWith("BLG-" + codeDepartBig)
                                             || t.Code.StartsWith("CLG-" + codeDepartBig)
                                             || t.Code.Contains("ALL")) // quyền
                                        ).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                if (approved != 0)
                {
                    query = query.Where(t => (approved == 1 && t.Members.Contains(CurrentUserName))
                    || (approved == 2 && !t.Members.Contains(CurrentUserName)));
                }
                if (!(string.IsNullOrWhiteSpace(departCode)))
                {
                    query = query.Where(t => t.Code.StartsWith("ALG-" + departCode)
                                             || t.Code.StartsWith("BLG-" + departCode)
                                             || t.Code.StartsWith("CLG-" + departCode));
                }
                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(t => (
                          t.Code.Contains(search)
                         || t.Subject.Contains(search)
                         || t.DocId.Contains(search)
                         || t.Creator.Contains(search)
                         || t.CreatorName.Contains(search)
                         || t.Signer.Contains(search)
                         || t.SignerName.Contains(search)
                         || t.Members.Contains(search)
                         || t.SentDeparts.Contains(search)));
                }

                // if (creator != 0)
                // {
                //     query = query.Where(t => (creator == 2 && t.Code.Contains("ALL"))
                //     || (creator == 1 && !t.Code.Contains("ALL")));
                // }

                query = query.OrderByDescending(t => t.CreateDate);
                if (createDate.HasValue)
                {
                    query = query.Where(t => t.CreateDate.Date == createDate.Value.Date);
                }
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatHrEdu10(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search);
                }
                return Ok(
                    new
                    {
                        total = total,
                        items = list,
                        //elapsedMs = stopwatch.ElapsedMilliseconds // 👈 trả thời gian thực thi về cho client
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

        [HttpGet("full")]
        public async Task<IActionResult> GetListFull(int page = 1, int pageSize = 150, string search = "", DateTime? createDate = null)
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.HrEdu10s.Include(c => c.Details).Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search) || t.Subject.Contains(search)
                || t.DocId.Contains(search)
                || t.Creator.Contains(search) || t.CreatorName.Contains(search)
                || t.Signer.Contains(search) || t.SignerName.Contains(search)
                || t.Members.Contains(search) || t.SentDeparts.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.CreateDate);
                if (createDate.HasValue)
                {
                    query = query.Where(t => t.CreateDate.Date == createDate.Value.Date);
                }
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatHrEdu10(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetListFull(page - 1, pageSize, search);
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

        [HttpGet("myDeparts")]
        public async Task<IActionResult> GetListDepart(int page = 1, int pageSize = 150, string search = "",
        DateTime? createDate = null, int approved = 0, int creator = 0, string departCode = "")
        {
            try
            {
                //var stopwatch = Stopwatch.StartNew(); // 👈 bắt đầu đo thời gian
                var currentUser = CurrentUser;

                var codeDepartBig = currentUser.DepartmentCode.Substring(0, 2) + "0"; // vd: "01" dành cho bộ phận
                var codeDepart = currentUser.DepartmentCode.Substring(0, 3); // vd: "01" dành cho tổ

                var query = db.HrEdu10s.AsNoTracking();
                if (!_allows.Contains(currentUser.UserName))
                {
                    query = query.Where(t => (t.Code.StartsWith("ALG-" + codeDepart)
                                             || t.Code.StartsWith("BLG-" + codeDepart)
                                             || t.Code.StartsWith("CLG-" + codeDepart)
                                             || t.Code.StartsWith("ALG-" + codeDepartBig)
                                             || t.Code.StartsWith("BLG-" + codeDepartBig)
                                             || t.Code.StartsWith("CLG-" + codeDepartBig)
                                             || t.Code.Contains("ALL")) // quyền
                                        ).AsNoTracking();
                }

                //#Total
                var total = await query.CountAsync();

                if (approved != 0)
                {
                    query = query.Where(t => (approved == 1 && t.Members.Contains(CurrentUserName))
                    || (approved == 2 && !t.Members.Contains(CurrentUserName)));
                }
                if (!(string.IsNullOrWhiteSpace(departCode)))
                {
                    query = query.Where(t => t.Code.StartsWith("ALG-" + departCode)
                                             || t.Code.StartsWith("BLG-" + departCode)
                                             || t.Code.StartsWith("CLG-" + departCode));
                }
                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(t => (
                          t.Code.Contains(search)
                         || t.Subject.Contains(search)
                         || t.DocId.Contains(search)
                         || t.Creator.Contains(search)
                         || t.CreatorName.Contains(search)
                         || t.Signer.Contains(search)
                         || t.SignerName.Contains(search)
                         || t.Members.Contains(search)
                         || t.SentDeparts.Contains(search)));
                }

                query = query.OrderByDescending(t => t.CreateDate);
                if (createDate.HasValue)
                {
                    query = query.Where(t => t.CreateDate.Date == createDate.Value.Date);
                }
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatHrEdu10(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetListDepart(page - 1, pageSize, search);
                }
                return Ok(
                    new
                    {
                        total = total,
                        items = list,
                        //elapsedMs = stopwatch.ElapsedMilliseconds // 👈 trả thời gian thực thi về cho client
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

        [HttpGet("signed-unsigned")]
        public async Task<IActionResult> SignedOrUnsigned(string code)
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var found = await db.HrEdu10s.FirstOrDefaultAsync(t => t.Code == code);
                if (found == null)
                {
                    return Error("Not found");
                }
                var parts = found.Code.Split('-');
                var formPrefix = parts[0].Trim().ToUpper();
                var departCode = parts[1] + "0";
                if (departCode == "ALL0")
                {
                    return Ok(
                    new
                    {
                        signeds = new List<string>(),
                        unsigneds = new List<string>()
                    }
                );
                }
                var signeds = string.IsNullOrWhiteSpace(found.Members)
                            ? new string[0]
                            : found.Members.Split(';');

                // var users = await db.Users
                //     .Where(t =>
                //         t.UserName.StartsWith("VNW") &&
                //         t.Status == IdentityStatus.Active &&
                //         t.DepartmentCode == departCode &&  !signeds.Contains(t.UserName)
                //     )
                //     .Select(t => t.UserName + "(" + t.FullName + ")")
                //     .ToListAsync();

                // Tách danh sách đã ký, chỉ lấy 10 ký tự đầu tiên (UserName)
                var signedUserNames = !string.IsNullOrWhiteSpace(found.Members)
                    ? found.Members
                        .Split(';', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Substring(0, 10))
                        .ToHashSet()
                    : new HashSet<string>();

                var users = await db.Users
                    .Where(t => t.UserName.StartsWith("VNW") &&
                                t.Status == IdentityStatus.Active &&
                                !string.IsNullOrWhiteSpace(t.DepartmentCode) &&
                                !signedUserNames.Contains(t.UserName))
                                .OrderBy(t => t.DepartmentCode).ToListAsync();

                // Áp dụng lọc theo departCode
                if (formPrefix == "CLG")
                {
                    var depPrefix3 = parts[1].Length >= 3 ? parts[1].Substring(0, 3) : parts[1];
                    users = users.Where(t => t.DepartmentCode == depPrefix3).ToList();
                }
                else if (departCode.Length >= 3 && departCode[2] == '0')
                {
                    users = users
                        .Where(t => departCode == "ALL0" || t.DepartmentCode.Substring(0, 2) == departCode.Substring(0, 2))
                        .ToList();
                }
                else
                {
                    users = users
                        .Where(t => departCode == "ALL0" || t.DepartmentCode == departCode)
                        .ToList();
                }

                return Ok(
                    new
                    {
                        signeds = signeds,
                        unsigneds = users.Any() ? users.Select(t => $"{t.UserName} ({t.FullName}-{t.DepartmentCode})") : null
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
                var query = db.HrEdu10s.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatHrEdu10(query).ToListAsync()).FirstOrDefault());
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

        [HttpPost("hrSeen/{code}")]
        public async Task<IActionResult> UpdateHrSeen(string code, string user)
        {
            try
            {
                var found = db.HrEdu10s.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    if (string.IsNullOrWhiteSpace(found.Members))
                        found.Members = String.Format("{0}-{1}", CurrentUserName, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    else
                        found.Members = (found.Members + String.Format(";{0}-{1}", CurrentUserName, DateTime.Now.ToString("yyyyMMdd-HHmmss")));
                    await db.SaveChangesAsync();
                    return Ok(new
                    {
                        code = code,
                        user = user,
                        Members = found.Members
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

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var admin = User.IsInRole("Administrators");
                var userName = CurrentUserName; //null or UserName
                var found = db.HrEdu10s.Include(c => c.Details).FirstOrDefault(t => t.Code == code);
                if (found != null)
                {
                    if (!(userName == "VNW0014502" || userName == "0012055"))
                    {
                        return Error("Bạn không có quyền để xóa");
                    }
                    if (found.Details != null && found.Details.Any())
                        db.HrEdu10Details.RemoveRange(found.Details);
                    db.HrEdu10s.Remove(found);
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

        [HttpGet("excel")]
        public async Task<IActionResult> ExportExcel(string code = "")
        {
            try
            {
                var found = await db.HrEdu10s.FirstOrDefaultAsync(t => t.Code == code);
                if (found == null)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        code = code
                    });
                }

                var parts = found.Code.Split('-');
                var formPrefix = parts[0].Trim().ToUpper();
                var departCode = parts[1] + "0";
                // if (departCode == "ALL0")
                // {
                //     return Ok(
                //     new
                //     {
                //         signeds = new List<string>(),
                //         unsigneds = new List<string>()
                //     }
                // );
                // }

                var signeds = string.IsNullOrWhiteSpace(found.Members)
                           ? new string[0]
                           : found.Members.Split(';');
                // Tách danh sách đã ký, chỉ lấy 10 ký tự đầu tiên (UserName)
                var signedUserNames = !string.IsNullOrWhiteSpace(found.Members)
                    ? found.Members
                        .Split(';', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Substring(0, 10))
                        .ToHashSet()
                    : new HashSet<string>();

                var users = await db.Users
                    .Where(t => t.UserName.StartsWith("VNW") &&
                                t.Status == IdentityStatus.Active &&
                                !string.IsNullOrWhiteSpace(t.DepartmentCode) &&
                                !signedUserNames.Contains(t.UserName))
                    .ToListAsync();

                // Áp dụng lọc theo departCode
                if (formPrefix == "CLG")
                {
                    var depPrefix3 = parts[1].Length >= 3 ? parts[1].Substring(0, 3) : parts[1];
                    users = users.Where(t => t.DepartmentCode == depPrefix3).ToList();
                }
                else if (departCode.Length >= 3 && departCode[2] == '0')
                {
                    users = users
                        .Where(t => departCode == "ALL0" || t.DepartmentCode.Substring(0, 2) == departCode.Substring(0, 2))
                        .ToList();
                }
                else
                {
                    users = users
                        .Where(t => departCode == "ALL0" || t.DepartmentCode == departCode)
                        .ToList();
                }

                var total = 0;
                if (signeds == null)
                {
                    total = users.Count();
                }
                else if (users == null)
                {
                    total = signeds.Count();
                }
                else if (signeds.Count() > users.Count())
                {
                    total = signeds.Count();
                }
                else
                {
                    total = users.Count();
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = code + ".xlsx";

                using (var workbook = new XLWorkbook())
                {
                    IXLWorksheet worksheet = workbook.Worksheets.Add("Report FHS");

                    worksheet.Cell("A1").Value = "Code:";
                    worksheet.Cell("B1").Value = found.Code;
                    worksheet.Range("B1:F1").Merge();

                    worksheet.Cell("A2").Value = "Subject:";
                    worksheet.Cell("B2").Value = found.Subject;
                    worksheet.Range("B2:F2").Merge();

                    // Định dạng cột và tiêu đề
                    worksheet.Column(1).Width = 10;
                    worksheet.Column(2).Width = 33;
                    worksheet.Column(3).Width = 30;

                    worksheet.Cell("A3").Value = "TT";
                    worksheet.Range("A3:A4").Merge();
                    worksheet.Cell("B3").Value = "已簽署";
                    worksheet.Range("B3:B4").Merge();
                    worksheet.Cell("C3").Value = "未簽署";
                    worksheet.Range("C3:F3").Merge();
                    worksheet.Cell("C4").Value = "人員代號";
                    worksheet.Cell("D4").Value = "姓名";
                    worksheet.Cell("E4").Value = "部門代號";
                    worksheet.Cell("F4").Value = "部門姓名";

                    worksheet.Range("A3:F4").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    worksheet.Range("A3:F4").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                    //font + size chữ
                    worksheet.Range("A1:F" + (total + 4)).Style.Font.FontName = "台塑體";
                    //worksheet.Range("C3:F" + (total + 3)).Style.Font.FontName = "台塑體";
                    worksheet.Range("A1:F" + (total + 4)).Style.Font.FontSize = 12;
                    worksheet.Range("A5:A" + (total + 4)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                    worksheet.Range("A5:A" + (total + 4)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                    worksheet.Range(string.Format("A3:F" + (total + 4))).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:F" + (total + 4))).Style.Border.LeftBorderColor = XLColor.Gray;
                    worksheet.Range(string.Format("A3:F" + (total + 4))).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:F" + (total + 4))).Style.Border.RightBorderColor = XLColor.Gray;
                    worksheet.Range(string.Format("A3:F5")).Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:F5")).Style.Border.TopBorderColor = XLColor.Gray;

                    worksheet.Column(1).Width = 10;
                    worksheet.Column(2).Width = 28;
                    worksheet.Column(3).Width = 16;
                    worksheet.Column(4).Width = 16;
                    worksheet.Column(5).Width = 16;
                    worksheet.Column(6).Width = 34;

                    var startRow = 4;
                    var endRow = 1;

                    for (int index = 1; index <= total; index++)
                    {
                        endRow = index + startRow;

                        //worksheet.Cell(endRow, 1).Value = (query[index - 1].CreateDate).ToString("yyyy/MM/dd HH:mm");
                        worksheet.Cell(endRow, 1).Value = index;
                        worksheet.Cell(endRow, 2).Value = (signeds != null && signeds.Count() >= index) ? signeds[index - 1] : "";
                        worksheet.Cell(endRow, 3).Value = (users != null && users.Count >= index) ? users[index - 1].UserName : "";
                        worksheet.Cell(endRow, 4).Value = (users != null && users.Count >= index) ? users[index - 1].FullName : "";
                        worksheet.Cell(endRow, 5).Value = (users != null && users.Count >= index) ? ("'" + users[index - 1].DepartmentCode) : "";
                        worksheet.Cell(endRow, 6).Value = (users != null && users.Count >= index) ? users[index - 1].DepartmentName : "";
                    }

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        // 👉 Cho phép frontend đọc được tên file từ header
                        Response.Headers.Add("Access-Control-Expose-Headers", "Content-Disposition");
                        return File(content, contentType, fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        [HttpGet("excelDepart")]
        public async Task<IActionResult> ExportExcelDepart(string search = "",
        DateTime? createDate = null, string departCode = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 10);
                var codeDepartBig = CurrentUser.DepartmentCode.Substring(0, 2) + "0"; // vd: "01" dành cho bộ phận
                var codeDepart = CurrentUser.DepartmentCode.Substring(0, 3); // vd: "01" dành cho tổ

                var query = db.HrEdu10s
                    .Include(c => c.Details)
                    .Where(t =>
                    //admin
                    (string.IsNullOrWhiteSpace(departCode) && (adminDepart || admin))
                    //members
                    || ((string.IsNullOrWhiteSpace(departCode)
                    || t.Code.StartsWith("ALG-" + departCode)
                         || t.Code.StartsWith("BLG-" + departCode)
                         || t.Code.StartsWith("CLG-" + departCode))
                    && (t.Code.StartsWith("ALG-" + codeDepart)
                         || t.Code.StartsWith("BLG-" + codeDepart)
                         || t.Code.StartsWith("CLG-" + codeDepart)
                         || t.Code.StartsWith("ALG-" + codeDepartBig)
                         || t.Code.StartsWith("BLG-" + codeDepartBig)
                         || t.Code.StartsWith("CLG-" + codeDepartBig)
                         || t.Code.Contains("ALL")) // quyền
                        &&
                        (string.IsNullOrWhiteSpace(search)
                         || t.Code.Contains(search)
                         || t.Subject.Contains(search)
                         || t.DocId.Contains(search)
                         || t.Creator.Contains(search)
                         || t.CreatorName.Contains(search)
                         || t.Signer.Contains(search)
                         || t.SignerName.Contains(search)
                         || t.Members.Contains(search)
                         || t.SentDeparts.Contains(search)))
                    )
                    .AsNoTracking();
                query = query.OrderByDescending(t => t.CreateDate);
                if (createDate.HasValue)
                {
                    query = query.Where(t => t.CreateDate.Date == createDate.Value.Date);
                }

                var total = query.Count();
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd-HHmm-") + departCode + ".xlsx";

                if (total <= 0)
                    return Error("Not data");

                using (var workbook = new XLWorkbook())
                {
                    IXLWorksheet worksheet = workbook.Worksheets.Add("Report FHS");

                    worksheet.Cell("A1").Value = "10分鐘教育訓練程式 ";
                    worksheet.Range("A1:F1").Merge();

                    // Định dạng cột và tiêu đề
                    worksheet.Column(1).Width = 10;
                    worksheet.Column(2).Width = 33;
                    worksheet.Column(3).Width = 30;
                    worksheet.Column(4).Width = 30;
                    worksheet.Column(5).Width = 40;
                    worksheet.Column(6).Width = 10;
                    worksheet.Column(7).Width = 15;

                    worksheet.Cell("A2").Value = "TT";
                    worksheet.Cell("B2").Value = "文件編號";//code
                    worksheet.Cell("C2").Value = "人員工號";//username (creator)
                    worksheet.Cell("D2").Value = "申請日期";//createDate
                    worksheet.Cell("E2").Value = "主旨";//subject
                    worksheet.Cell("F2").Value = "已簽名";
                    worksheet.Cell("G2").Value = "數量總計"; //total

                    worksheet.Range("A1:G2").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    worksheet.Range("A2:G2").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                    //font + size chữ
                    worksheet.Range("A1:E" + (total + 3)).Style.Font.FontName = "台塑體";
                    //worksheet.Range("C3:F" + (total + 3)).Style.Font.FontName = "台塑體";
                    worksheet.Range("A1:G" + (total + 3)).Style.Font.FontSize = 12;
                    worksheet.Range("A3:A" + (total + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                    worksheet.Range("A3:A" + (total + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                    worksheet.Range(string.Format("A3:G" + (total + 3))).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:G" + (total + 3))).Style.Border.LeftBorderColor = XLColor.Gray;
                    worksheet.Range(string.Format("A3:G" + (total + 3))).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:G" + (total + 3))).Style.Border.RightBorderColor = XLColor.Gray;
                    worksheet.Range(string.Format("A3:G5")).Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    worksheet.Range(string.Format("A3:G5")).Style.Border.TopBorderColor = XLColor.Gray;

                    var startRow = 3;
                    var endRow = 1;
                    var items = query.ToList();

                    for (int index = 0; index < total; index++)
                    {
                        endRow = index + startRow;

                        //worksheet.Cell(endRow, 1).Value = (query[index - 1].CreateDate).ToString("yyyy/MM/dd HH:mm");
                        worksheet.Cell(endRow, 1).Value = index + 1;
                        worksheet.Cell(endRow, 2).Value = items[index].Code;
                        worksheet.Cell(endRow, 3).Value = $"{items[index].Creator} {items[index].CreatorName}";
                        worksheet.Cell(endRow, 4).Value = items[index].CreateDate.ToString("yyyy-MM-dd HH:mm");
                        worksheet.Cell(endRow, 5).Value = items[index].Subject;
                        worksheet.Cell(endRow, 6).Value = string.IsNullOrWhiteSpace(items[index].Members) ? 0 : items[index].Members.Split(";").Count();
                        worksheet.Cell(endRow, 7).Value = GetCountUserOfDepart(items[index].Code, items[index].Members);
                    }

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        // 👉 Cho phép frontend đọc được tên file từ header
                        Response.Headers.Add("Access-Control-Expose-Headers", "Content-Disposition");
                        return File(content, contentType, fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        public int GetCountUserOfDepart(string code, string members)
        {
            if (string.IsNullOrWhiteSpace(code))
                return 0;

            var parts = code.Split('-');
            var formPrefix = parts[0].Trim().ToUpper();
            var departCode = parts[1]; // ví dụ: "A70"

            if (departCode == "ALL")
            {
                return db.Users.Count(t => t.Status == IdentityStatus.Active
                && t.UserName.Contains("VNW") && !string.IsNullOrWhiteSpace(t.DepartmentCode)
                && !_admins.Contains(t.UserName));
            }

            if (formPrefix == "CLG")
            {
                var depPrefix3 = departCode.Length >= 3 ? departCode.Substring(0, 3) : departCode;
                return db.Users.Count(t =>
                    t.Status == IdentityStatus.Active &&
                    t.UserName.Contains("VNW") &&
                    !string.IsNullOrWhiteSpace(t.DepartmentCode) &&
                    t.DepartmentCode == depPrefix3 &&
                    !_admins.Contains(t.UserName)
                );
            }

            if (departCode.EndsWith("0"))
            {
                // VD: A70 -> lấy tất cả A70, A71, A72...
                string prefix = departCode.Substring(0, 2); // "A7"
                return db.Users.Count(t =>
                t.Status == IdentityStatus.Active &&
                    t.UserName.Contains("VNW") &&
                    !string.IsNullOrWhiteSpace(t.DepartmentCode) &&
                    t.DepartmentCode.StartsWith(prefix)
                    && !_admins.Contains(t.UserName)
                );
            }
            else
            {
                // VD: A72 -> chỉ lấy đúng A72
                return db.Users.Count(t =>
                t.Status == IdentityStatus.Active &&
                    t.UserName.Contains("VNW") &&
                    !string.IsNullOrWhiteSpace(t.DepartmentCode) &&
                    t.DepartmentCode.StartsWith(departCode)
                    && !_admins.Contains(t.UserName)
                );
            }
        }

    }

    public class SignedUnsignedBody
    {
        public List<string> Signeds { get; set; }
        public List<string> Unsigneds { get; set; }
    }
}