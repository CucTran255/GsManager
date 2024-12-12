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

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class ManagerInternalsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null, string depart = null, bool sort = false)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepartment = CurrentUser.Roles.Any(t => t.RoleId == 4);
                var currentDate = DateTime.Now;

                string currentDepart = CurrentUser.DepartmentCode;
                var found = db.UserFormosa.FirstOrDefault(t => t.UserName == userName);
                if (found != null)
                {
                    currentDepart = found.DepartmentCode;
                }
                var query = db.ManagerInternals
                .Where(t => (admin || t.Creator == userName) ||
                (adminDepartment && t.DepartmentCode == currentDepart)).AsNoTracking();

                var totalMonth = query.Count(t => t.DateConfirmed.Year == currentDate.Year && t.DateConfirmed.Month == currentDate.Month);
                var totalDay = query.Count(t => t.DateConfirmed.Date == currentDate.Date);

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Creator.Contains(search.ToUpper()) || t.CreatorName.Contains(search)
                                || t.Code.Contains(search) || t.DepartmentCode.Contains(search) || t.DepartmentNameVi.Contains(search) || t.DepartmentNameTw.Contains(search))
                                && (string.IsNullOrWhiteSpace(code) || t.Code == code)
                                && (depart == null || t.DepartmentCode == depart)).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (sort)
                {
                    query = query.OrderBy(t => t.DateConfirmed);
                }
                else
                    query = query.OrderByDescending(t => t.DateConfirmed);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerInternal(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, creator, depart, sort);
                }
                return Ok(new
                {
                    total = total,
                    totalMonth = totalMonth,
                    totalDay = totalDay,
                    items = list,
                });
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
        public async Task<IActionResult> Create([FromBody] ManagerInternal model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                if (!(admin || adminDepart))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Bạn không có quyền thực hiện thao tác này"
                    });
                }

                string userName = CurrentUser.UserName;
                // var user = db.UserFormosa.FirstOrDefault(t => t.UserName == userName);
                // if (user == null)
                // {
                //     return Error(new
                //     {
                //         error = true,
                //         Message = "Bạn chưa thiết lập mã bộ phận của bạn"
                //     });
                // }
                var depart = db.DepartFormosa.FirstOrDefault(t => t.Code == model.DepartmentCode);
                if (depart == null)
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Mã Bộ phận này không có trên hệ thống"
                    });
                }
                var currentDate = DateTime.Now;
                string firstCode = model.DepartmentCode.Substring(0, 2);

                string code = string.Format("{0}-{1}-{2}", firstCode, currentDate.ToString("yyyyMMdd").Substring(1, 7), currentDate.ToString("HHmm"));
                if (db.ManagerInternals.Any(t => t.Code == code))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Trùng mã đơn, xin hãy chờ hệ thống xử lý 30s"
                    });
                }

                //#. check user
                string creator = null;
                try
                {
                    var user1 = await userManager.FindByNameAsync(model.Creator);
                    if (user1 != null)
                    {
                        creator = user1.FullName.Length > 10 ? user1.FullName.Substring(user1.FullName.Length - 10, 10) : user1.FullName;
                    }
                    else
                    {
                        return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Creator));
                    }

                }
                catch { }


                TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)

                var obj = new ManagerInternal
                {
                    Code = code,

                    Creator = model.Creator,
                    CreatorName = creator,
                    //
                    DepartmentCode = model.DepartmentCode,
                    DepartmentNameVi = depart != null ? depart.NameVi : CurrentUser.DepartmentName,
                    DepartmentNameTw = depart != null ? depart.NameTw : CurrentUser.DepartmentName,
                    //
                    Note = model.Note,
                    DateConfirmed = model.DateConfirmed,//.Date + ts,

                    CreateDate = currentDate
                };

                db.ManagerInternals.Add(obj);
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] ManagerInternal model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                if (!(admin || adminDepart))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Bạn không có quyền thực hiện thao tác này"
                    });
                }
                
                var currentDate = DateTime.Now;

                var found = await db.ManagerInternals.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    try
                    {
                        if (model.DepartmentCode != found.DepartmentCode)
                        {
                            string userName = CurrentUser.UserName;
                            // var user = db.UserFormosa.FirstOrDefault(t => t.UserName == userName);
                            // if (user == null)
                            // {
                            //     return Error(new
                            //     {
                            //         error = true,
                            //         Message = "Bạn chưa thiết lập mã bộ phận của bạn"
                            //     });
                            // }

                            var depart = db.DepartFormosa.FirstOrDefault(t => t.Code == model.DepartmentCode);
                            if (depart == null)
                            {
                                return Error(new
                                {
                                    error = true,
                                    Message = "Mã Bộ phận này không có trên hệ thống"
                                });
                            }
                            found.DepartmentCode = model.DepartmentCode;
                            found.DepartmentNameVi = depart != null ? depart.NameVi : CurrentUser.DepartmentName;
                            found.DepartmentNameTw = depart != null ? depart.NameTw : CurrentUser.DepartmentName;
                        }


                        if (found.Creator != model.Creator)
                        {
                            var user1 = await userManager.FindByNameAsync(model.Creator);
                            if (user1 != null)
                            {
                                found.Creator = model.Creator;
                                found.CreatorName = user1.FullName;
                            }
                        }

                    }
                    catch { }

                    //#2save
                    found.DateConfirmed = model.DateConfirmed;
                    found.Note = model.Note;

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
                return Json(new
                {
                    error = true,
                    Message = ex.Message,
                    detail = ex
                });
            }
        }

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3 || t.RoleId == 10);
                var found = await db.ManagerInternals.FirstOrDefaultAsync(t => t.Code == code);

                var isAllow = admin || (found.Creator == CurrentUser.UserName && found.CreateDate >= DateTime.Now.AddDays(-7));

                if (found != null && isAllow)
                {
                    db.ManagerInternals.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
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

        [HttpGet("detail/{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var found = await db.ManagerInternals.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    return Ok(found);
                }
                return Error("Not found!");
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


        public IQueryable<ManagerInternal> GetDataExcel(int page = 1, int pageSize = 50,
                                string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null)
        {
            try
            {
                if (!from.HasValue)
                {
                    from = (DateTime.Now).AddDays(-1);
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }
                var query = db.ManagerInternals.Where(t => from.Value.Date <= t.DateConfirmed.Date && t.DateConfirmed.Date <= to.Value.Date).AsNoTracking();

                return query;
            }
            catch
            {
                return null;
            }
        }
        [HttpGet("excelData")]
        public async Task<IActionResult> ExcelData(int page = 1, int pageSize = 50,
                        string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null)
        {
            try
            {
                var query = GetDataExcel(page, pageSize, search, code, creator, from, to);
                if (!query.Any())
                {
                    return Ok(new
                    {
                        Notify = "Không có dữ liệu để xuất",
                        DateFrom = from,
                        DateTo = to
                    });
                }
                var total = await query.CountAsync();
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerInternal(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await ExcelData(page - 1, pageSize, search, code, creator, from, to);
                }
                return Ok(new
                {
                    total = total,
                    items = list
                });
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

        [HttpGet("excel")]
        public async Task<IActionResult> ExportExcel(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null)
        {
            try
            {
                // var date = DateTime.Now.Date;//neu khong co thi lay ngay hien tai
                // if (!string.IsNullOrEmpty(dateSend))
                // {
                //     date = DateTime.Parse(dateSend);
                // }
                if (!from.HasValue)
                {
                    from = (DateTime.Now).AddDays(-1);
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }

                var query = GetDataExcel(page, pageSize, search, code, creator, from, to).ToList();
                if (query.Count == 0)
                {
                    return Ok(new
                    {
                        Notify = "Không có dữ liệu để xuất",
                        DateFrom = from,
                        DateTo = to
                    });
                }
                //department
                var departs = db.DepartFormosa.ToList();

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Internal.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");


                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:G2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A2:G2").Style.Border.BottomBorderColor = XLColor.Gray;
                        worksheet.Range("A4:G4").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A4:G4").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 4) + ":G" + (query.Count + 4)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 4) + ":G" + (query.Count + 4)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("G3:G" + (query.Count + 4)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("G3:G" + (query.Count + 4)).Style.Border.RightBorderColor = XLColor.Gray;

                        //thin title
                        worksheet.Range("A3:G4").Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:G4").Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("B3:G3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("B3:G3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A5:G" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A5:G" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        //title
                        worksheet.Range("A1:G1").Merge();
                        worksheet.Range("B2:G2").Merge();
                        //worksheet.Range("C2:M2").Merge();
                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        worksheet.Range("A3:A4").Merge();
                        worksheet.Range("B3:C3").Merge();
                        worksheet.Range("D3:D4").Merge();
                        worksheet.Range("E3:F3").Merge();
                        worksheet.Range("G3:G4").Merge();

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 15;
                        worksheet.Column(3).Width = 18;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 18;
                        worksheet.Column(6).Width = 18;
                        worksheet.Column(7).Width = 23;

                        worksheet.Row(3).Height = 50;

                        worksheet.Range("A3:G4").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("A3:G4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //center content
                        worksheet.Range("A5:G" + (query.Count + 4)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A5:G" + (query.Count + 4)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B3:B26").Style.Font.FontName = "台塑體";
                        worksheet.Range("B3:B26").Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "DỮ LIỆU NHẬN BƯU KIỆN NỘI BỘ";
                        r1.Style.Font.FontName = "Times New Roman";// "台塑體";
                        r1.Style.Font.FontSize = 22;
                        r1.Style.Font.Underline = XLFontUnderlineValues.Single;
                        r1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        r1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var b2 = worksheet.Cells("B2");
                        b2.Value = "日期:" + DateTime.Now.ToString("yyyy/MM/dd");
                        b2.Style.Font.FontName = "台塑體";
                        b2.Style.Font.FontSize = 14;
                        b2.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

                        var a3 = worksheet.Cells("A3");
                        a3.Value = "項次 ";//"項文";
                        a3.Style.Font.FontName = "台塑體";
                        a3.Style.Font.FontSize = 12;


                        var b3 = worksheet.Cells("B3");
                        b3.Value = "Bộ phận\n部門代號"; // "廠處別";
                        b3.Style.Font.FontName = "台塑體";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var b4 = worksheet.Cells("B4");
                        b4.Value = "Mã BP \n代碼部門";
                        b4.Style.Font.FontName = "台塑體";
                        b4.Style.Font.FontSize = 12;
                        b4.Style.Alignment.WrapText = true;
                        b4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var c4 = worksheet.Cells("C4");
                        c4.Value = "Tên BP \n名稱部門";
                        c4.Style.Font.FontName = "台塑體";
                        c4.Style.Font.FontSize = 12;
                        c4.Style.Alignment.WrapText = true;
                        c4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var d3 = worksheet.Cells("D3");
                        d3.Value = "Thời gian nhận phát văn kiện\n收發日期及時間";
                        d3.Style.Font.FontName = "台塑體";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;

                        var e3 = worksheet.Cells("E3");
                        e3.Value = "Nhân viên\n人員代號";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        //
                        var e4 = worksheet.Cells("E4");
                        e4.Value = "Mã nhân viên \n收發件人員代號";
                        e4.Style.Font.FontName = "台塑體";
                        e4.Style.Font.FontSize = 12;
                        e4.Style.Alignment.WrapText = true;
                        var f4 = worksheet.Cells("F4");
                        f4.Value = "Họ tên\n收件姓名";
                        f4.Style.Font.FontName = "台塑體";
                        f4.Style.Font.FontSize = 12;
                        f4.Style.Alignment.WrapText = true;
                        f4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        f4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var g3 = worksheet.Cells("G3");
                        g3.Value = "Ghi chú \n備註";
                        g3.Style.Font.FontName = "台塑體";
                        g3.Style.Font.FontSize = 12;
                        g3.Style.Alignment.WrapText = true;

                        //Content
                        var startRow = 3;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].DepartmentCode;
                            worksheet.Cell(endRow, 3).Value = query[index - 1].DepartmentNameTw;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].DateConfirmed.ToString("yyyy-MM-dd HH:mm");
                            worksheet.Cell(endRow, 5).Value = query[index - 1].Creator;
                            worksheet.Cell(endRow, 6).Value = query[index - 1].CreatorName;
                            worksheet.Cell(endRow, 7).Value = query[index - 1].Note;
                        }
                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("B" + endRow + ":C" + endRow).Merge();
                        worksheet.Range("D" + endRow + ":E" + endRow).Merge();

                        worksheet.Range("B" + (endRow + 1) + ":C" + (endRow + 1)).Merge();
                        worksheet.Range("D" + (endRow + 1) + ":E" + (endRow + 1)).Merge();

                        var tt = worksheet.Cells("B" + endRow);
                        tt.Value = "合計：";
                        tt.Style.Font.FontName = "台塑體";
                        tt.Style.Font.FontSize = 12;
                        tt.Style.Font.FontColor = XLColor.Red;
                        tt.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tt.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //worksheet.Cell(endRow, 1).Value = index;
                        worksheet.Cell(endRow, 4).Value = string.Format("'{0}", query.Count);

                        var tg = worksheet.Cells("B" + (endRow + 1));
                        tg.Value = "時間：";
                        tg.Style.Font.FontName = "台塑體";
                        tg.Style.Font.FontSize = 12;
                        tg.Style.Font.FontColor = XLColor.Red;
                        tg.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        tg.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        worksheet.Cell(endRow + 1, 4).Value = string.Format("{0} - {1}", from.Value.ToString("yyyy/MM/dd"), to.Value.ToString("yyyy/MM/dd"));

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
                    return Error();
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