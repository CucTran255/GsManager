using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using ClosedXML.Excel;
using System.IO;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/luckies")]
    [ApiController]
    public class LuckiesController : BaseController
    {
        [HttpGet]
        //[GsAuthorize(Caps = "Position.Manage")]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
        string search = "", string code = "")
        {
            //#Init
            var query = db.Luckies
            .Where(t => (code == "" || t.Code == code) && (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
            || t.FullName.Contains(search) || t.DepartmentCode.Contains(search) || t.DepartmentName.Contains(search))).AsNoTracking();
            //#Total
            var total = await query.CountAsync();
            query = query.OrderByDescending(t => t.CreateDate);
            //#Size
            query = query.Skip((page - 1) * pageSize).Take(pageSize);
            var list = await FormatLucky(query).ToListAsync();

            if (page > 1 && list.Count == 0)
            {
                return await GetList(page - 1, pageSize, search);
            }

            return Ok(
                new
                {
                    total = total,
                    items = list

                }
            );
        }

        [HttpGet("check")]
        //[GsAuthorize(Caps = "Position.Manage")]
        public async Task<IActionResult> CheckOk(string code = "")
        {
            return Ok(new
            {
                check = (db.Luckies.Any(t => t.Code == code))
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create(string code)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var obj = new Lucky
                    {
                        Code = code,
                        CreateDate = DateTime.Now

                    };

                    db.Luckies.Add(obj);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return ModelError();
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        //
        [HttpPut]
        public async Task<IActionResult> Update(string code)
        {
            try
            {
                var found = await db.Luckies.FirstOrDefaultAsync(t => t.Code.Trim().ToUpper() == code.Trim().ToUpper());
                if (found != null)
                {
                    db.Entry(found).CurrentValues.SetValues(new
                    {
                        CreateDate = DateTime.Now
                    });
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error(new
                {
                    Message = string.Format("Không tìm thấy mã {0} này trong hệ thống", code)
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        //
        [HttpDelete()]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var admin = User.IsInRole("Administrators") || CurrentUser.UserName == "VNW0000660" || CurrentUser.UserName == "VNW0002147";
                var found = await db.Luckies.FirstOrDefaultAsync(t => t.Code == code);
                if (found != null && admin)
                {
                    db.Luckies.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        [HttpPost("resetDate")]
        public async Task<IActionResult> ResetDate(string code)
        {
            try
            {
                var found = await db.Luckies.FirstOrDefaultAsync(t => t.Code.Trim().ToUpper() == code.Trim().ToUpper());
                if (found != null)
                {
                    db.Entry(found).CurrentValues.SetValues(new
                    {
                        CreateDate = DateTime.Parse("1900-01-01 01:11")
                    });
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error(new
                {
                    Message = string.Format("Không tìm thấy mã {0} này trong hệ thống", code)
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    Error = true,
                    Message = ex.Message
                });
            }
        }

        [HttpGet("excel")]
        public async Task<IActionResult> ExcelInfoUser(DateTime healthDate, bool? isHealth = null, int page = 1, int pagesize = 100,
                     string search = "", string department = "", string company = "", bool current = false)
        {
            var data = await db.Luckies.OrderByDescending(t => t.FullName).ToListAsync();
            if (data.Count() >= 0)
            {
                var date = healthDate.ToString("yyyy/MM/dd HH:mm");
                var maxRows = data.Count();
                var query = data;
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = "dai-hoi-cong-doan.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Cong Doan FHS");

                        // worksheet.Range("A1:T1").Style.Fill.BackgroundColor = XLColor.White;
                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:F2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;

                        //title
                        worksheet.Range("A1:F1").Merge();

                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        // worksheet.Range("A3:A6").Merge(); worksheet.Range("A3:A6").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        //căn giữa ngang 
                        //worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 15;
                        worksheet.Column(3).Width = 30;
                        worksheet.Column(4).Width = 15;
                        worksheet.Column(5).Width = 40;
                        worksheet.Column(6).Width = 20;

                        maxRows = maxRows + 3;
                        worksheet.Range("A1:A" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("B3:B" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("C3:C" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("D3:D" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("E3:E" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("F3:F" + maxRows).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);


                        //font + size chữ theo cột B
                        // worksheet.Range("D3:D" + maxRows).Style.Font.FontName = "台塑體";
                        worksheet.Range("D3:D" + maxRows).Style.Font.FontSize = 12;
                        // worksheet.Range("F3:F" + maxRows).Style.Font.FontName = "台塑體";
                        worksheet.Range("F3:F" + maxRows).Style.Font.FontSize = 12;
                        // worksheet.Range("H3:H" + maxRows).Style.Font.FontName = "台塑體";
                        //worksheet.Range("H3:H" + maxRows).Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "DANH SÁCH ĐẠI BIỂU CÔNG ĐOÀN FHS";
                        //r1.Style.Font.FontName = "台塑體";
                        r1.Style.Font.FontSize = 22;
                        r1.Style.Font.Underline = XLFontUnderlineValues.Single;
                        r1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var a2 = worksheet.Cells("A2");
                        a2.Value = "STT";
                        a2.Style.Font.FontName = "台塑體";
                        a2.Style.Font.FontSize = 12;
                        a2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        //b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Justify);

                        var b2 = worksheet.Cells("B2");
                        b2.Value = "Mã Nhân Viên";
                        //b2.Style.Font.FontName = "台塑體";
                        b2.Style.Font.FontSize = 12;
                        b2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var c2 = worksheet.Cells("C2");
                        c2.Value = "Họ và Tên";
                        //c2.Style.Font.FontName = "台塑體";
                        c2.Style.Font.FontSize = 12;
                        c2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var d2 = worksheet.Cells("D2");
                        d2.Value = "Mã Bộ Phận";
                        //d2.Style.Font.FontName = "台塑體";
                        d2.Style.Font.FontSize = 12;
                        d2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var e2 = worksheet.Cells("E2");
                        e2.Value = "Tên Bộ Phận";
                        //e2.Style.Font.FontName = "台塑體";
                        e2.Style.Font.FontSize = 12;
                        e2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var f2 = worksheet.Cells("F2");
                        f2.Value = "Thời Gian";
                        //f2.Style.Font.FontName = "台塑體";
                        f2.Style.Font.FontSize = 12;
                        f2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //Content
                        var startRow = 1;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].Code;
                            worksheet.Cell(endRow, 3).Value = query[index - 1].FullName;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].DepartmentCode;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].DepartmentName;
                            if (query[index - 1].CreateDate.Year > 2020)
                                worksheet.Cell(endRow, 6).Value = query[index - 1].CreateDate.ToString("yyyy-MM-dd HH:mm");
                            //worksheet.Cell(endRow, 7).Value = date;
                        }
                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("A" + endRow + ":B" + endRow).Merge();
                        var tt = worksheet.Cells("A" + endRow);
                        tt.Value = "SUM: " + query.Count;
                        //tt.Style.Font.FontName = "台塑體";
                        tt.Style.Font.FontSize = 12;
                        //date
                        endRow = endRow + 1;
                        worksheet.Range("A" + endRow + ":C" + endRow).Merge();
                        tt = worksheet.Cells("A" + endRow);
                        tt.Value = "Date export: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                        //tt.Style.Font.FontName = "台塑體";
                        tt.Style.Font.FontSize = 12;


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
                    return Error(new
                    {
                        Message = ex.Message
                    });
                }
            }
            return Error(new
            {
                Error = true,
                date = healthDate.ToString("yyyy/MM/dd HH:mm"),
                page = page,
                pagesize = pagesize,
            });

        }



    }
}
