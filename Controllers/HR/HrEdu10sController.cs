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
    public class HrEdu10sController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150, string search = "", DateTime? createDate = null)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 12);
                var codeDepart = CurrentUser.DepartmentCode.Substring(0,3);

                var query = db.HrEdu10s.Include(c=>c.Details).Where(t =>
                (t.Code.Contains(codeDepart) || t.Code.Contains("ALL")) //permission
                &&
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

        [HttpGet("full")]
        public async Task<IActionResult> GetListFull(int page = 1, int pageSize = 150, string search = "", DateTime? createDate = null)
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.HrEdu10s.Include(c=>c.Details).Where(t =>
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
                        found.Members = String.Format("{0}-{1}", CurrentUserName,DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    else
                        found.Members = (found.Members + String.Format(";{0}-{1}", CurrentUserName,DateTime.Now.ToString("yyyyMMdd-HHmmss")));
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
                var user = CurrentUser; //null or UserName
                var found = db.HrEdu10s.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    if (!(admin || CurrentUserName == found.Creator))
                    {
                        return Error("Bạn không có quyền để xóa");
                    }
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
        public async Task<IActionResult> ExportExcel(DateTime? from = null, DateTime? to = null)
        {
            try
            {
                if (!from.HasValue)
                {
                    from = DateTime.Now;
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }

                var query = db.HrEdu10s.Where(t => from.Value.Date <= t.CreateDate.Date && t.CreateDate.Date <= to.Value.Date).ToList();

                if (query.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        to = to,
                        from = from
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Card.xlsx";

                using (var workbook = new XLWorkbook())
                {
                    IXLWorksheet worksheet = workbook.Worksheets.Add("Report FHS");

                    // Định dạng cột và tiêu đề
                    worksheet.Column(1).Width = 18;
                    worksheet.Column(2).Width = 18;
                    worksheet.Column(3).Width = 15;
                    worksheet.Column(4).Width = 15;
                    worksheet.Column(5).Width = 25;
                    worksheet.Column(6).Width = 18;
                    worksheet.Column(7).Width = 15;

                    worksheet.Cell("A1").Value = "日期";
                    worksheet.Cell("B1").Value = "借用人員代號"; //VNW nv mượn
                    worksheet.Cell("C1").Value = "姓名"; //tên ng mượn
                    worksheet.Cell("D1").Value = "臨時卡編號"; //mã thẻ tạm
                    worksheet.Cell("E1").Value = "原因別"; //lý do
                    worksheet.Cell("F1").Value = "歸還日期"; //ngày trả
                    worksheet.Cell("G1").Value = "電話號碼"; //other

                    worksheet.Range("A1:G1").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                    worksheet.Range("A1:G1").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                    //font + size chữ
                    worksheet.Range("A1:G1").Style.Font.FontName = "台塑體";
                    worksheet.Range("C1:C" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                    worksheet.Range("A1:G" + (query.Count + 3)).Style.Font.FontSize = 12;

                    var startRow = 1;
                    var endRow = 1;

                    for (int index = 1; index <= query.Count; index++)
                    {
                        endRow = index + startRow;

                        worksheet.Cell(endRow, 1).Value = (query[index - 1].CreateDate).ToString("yyyy/MM/dd HH:mm");
                        worksheet.Cell(endRow, 2).Value = query[index - 1].Code;
                        worksheet.Cell(endRow, 3).Value = query[index - 1].Subject;
                        worksheet.Cell(endRow, 4).Value = query[index - 1].DocId;
                        worksheet.Cell(endRow, 5).Value = query[index - 1].Creator;
                        worksheet.Cell(endRow, 6).Value = query[index - 1].Creator;
                        worksheet.Cell(endRow, 7).Value = query[index - 1].Creator;
                    }

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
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
    }
}