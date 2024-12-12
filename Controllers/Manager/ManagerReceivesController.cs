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
using Microsoft.EntityFrameworkCore.Internal;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class ManagerReceivesController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null, string supervisor = null, string signerSenior = null,
                 ExpressStatus? status = null, bool sort = false, bool? isPrivate = null, ExpressType? type = null)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);// || t.RoleId == 11);
                var departCode = CurrentUser.DepartmentCode.Substring(0, 1);
                var query = db.ManagerReceives
                .Where(t => admin || t.Creator.Trim().ToUpper() == userName.Trim().ToUpper() || t.Sender.Trim().ToUpper() == userName.Trim().ToUpper()
                || t.Receiver.Trim().ToUpper() == userName.Trim().ToUpper() || ((isPrivate == null || t.IsPrivate == isPrivate.Value) && admin)
                || (t.IsPrivate == true && (t.Creator.Trim().ToUpper() == userName.Trim().ToUpper() || t.Receiver.Trim().ToUpper() == userName.Trim().ToUpper()))
                || (t.IsPrivate == false && t.DepartReceiving.Substring(0, 1) == departCode)).AsNoTracking();

                var totalTemp = await query.CountAsync(t => t.Status == ExpressStatus.SaveTemp);
                var totalPending = await query.CountAsync(t => t.Status == ExpressStatus.Pending);
                var totalSuccess = await query.CountAsync(t => t.Status == ExpressStatus.Success);

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Creator.Contains(search.ToUpper()) || t.Sender.Contains(search.ToUpper()) || t.Receiver.Contains(search.ToUpper())
                                 || t.ReceiverName.Contains(search) || t.ParcelCode.Contains(search) || t.ExpressCompany.Contains(search)
                                || t.Code.Contains(search) || t.CreatorName.Contains(search) || t.SenderAddress.Contains(search))
                                && (string.IsNullOrWhiteSpace(code) || t.Code == code)
                                && (status == null || t.Status == status)
                                && (type == null || t.ExpressType == type)).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (sort)
                {
                    query = query.OrderBy(t => t.OutReceiptDate);
                }
                else
                    query = query.OrderByDescending(t => t.OutReceiptDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerReceive(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, creator, supervisor, signerSenior, status, sort, isPrivate, type);
                }
                return Ok(new
                {
                    total = total,
                    totalTemp = totalTemp,
                    totalPending = totalPending,
                    totalSuccess = totalSuccess,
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
        public async Task<IActionResult> Create([FromBody] ManagerReceive model)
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

                if (string.IsNullOrWhiteSpace(model.Creator))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Mã người tạo là bắt buộc nhập."
                    });
                }
                var currentDate = DateTime.Now;
                string code = string.Format("{0}-{1}", currentDate.ToString("yyyyMMdd").Substring(1, 7), currentDate.ToString("HHmmss"));

                if (db.ManagerReceives.Any(t => t.Code == code))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Trùng mã đơn, xin hãy chờ hệ thống xử lý 30s"
                    });
                }

                //#. check user
                string creator = null;
                string receiver = null;
                try
                {
                    model.Creator = model.Creator.ToUpper().Trim();
                    var user1 = await userManager.FindByNameAsync(model.Creator);
                    if (user1 != null)
                    {
                        creator = user1.FullName.Length > 30 ? user1.FullName.Substring(user1.FullName.Length - 30, 30) : user1.FullName;
                    }
                    else
                    {
                        return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Creator));
                    }

                    if (!string.IsNullOrWhiteSpace(model.Receiver))
                    {
                        model.Receiver = model.Receiver.ToUpper().Trim();
                        var user3 = await userManager.FindByNameAsync(model.Receiver);
                        if (user3 != null)
                        {
                            receiver = user3.FullName.Length > 10 ? user3.FullName.Substring(user1.FullName.Length - 10, 10) : user3.FullName;
                        }
                        else
                        {
                            return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Receiver));
                        }
                    }

                }
                catch { }


                TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)

                var obj = new ManagerReceive
                {
                    Code = code,

                    Creator = model.Creator,
                    CreatorName = creator,
                    Sender = model.Sender,
                    Receiver = model.Receiver,
                    ReceiverName = receiver,
                    ReceiverDate = model.ReceiverDate,
                    //
                    ExpressCompany = model.ExpressCompany,
                    ParcelCode = model.ParcelCode,
                    OutReceiptDate = model.OutReceiptDate,
                    ExpressType = model.ExpressType,
                    SenderAddress = model.SenderAddress,
                    DepartReceiving = model.DepartReceiving,
                    RecipientsOnParcel = model.RecipientsOnParcel,
                    //
                    IsPrivate = model.IsPrivate,

                    CreateDate = currentDate,
                    Status = model.Status
                };

                db.ManagerReceives.Add(obj);
                await db.SaveChangesAsync();
                //notify
                var users = db.Users.Where(t =>
                ((model.Status == ExpressStatus.PersonnelReturn || model.Status == ExpressStatus.Success) && t.UserName == model.Creator)
                || (model.Status == ExpressStatus.Pending && t.UserName == model.Receiver));
                if (users.Any())
                {
                    await SendNotificationAsync("FHS Bưu kiện nhận",
                          string.Format("{0} {1} đã cập nhật đơn code:{2} （有人更新了一個單）", CurrentUser.UserName, CurrentUser.FullName, model.Code),
                          string.Format("send/{0}", model.Code),
                          users.Select(t => t.Id).ToArray());
                    // //send note
                    string to = string.Join(",", users.Select(t => t.UserName + "@vnfpg"));
                    string content = string.Format("<b>{0} {1} đã cập nhật đơn code:{2}</b><br/>- Step 1: Open FHS VN <br/>- Step 2: search code <code>{2}</code>", CurrentUser.UserName, CurrentUser.FullName, model.Code);
                    await SendNoteAsync(to, "FHS Bưu kiện nhận " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), content);
                }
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
        public async Task<IActionResult> Update(string code, [FromBody] ManagerReceive model)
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

                if (string.IsNullOrWhiteSpace(model.Creator))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Mã người tạo là bắt buộc nhập."
                    });
                }

                var currentDate = DateTime.Now;

                var found = await db.ManagerReceives.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    try
                    {
                        if (found.Creator != model.Creator)
                        {
                            model.Creator = model.Creator.ToUpper().Trim();
                            var user1 = await userManager.FindByNameAsync(model.Creator);
                            if (user1 != null)
                            {
                                found.Creator = model.Creator;
                                found.CreatorName = user1.FullName.Length > 30 ? user1.FullName.Substring(user1.FullName.Length - 30, 30) : user1.FullName;
                            }
                            else
                            {
                                return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Creator));
                            }
                        }

                        if (found.Receiver != model.Receiver)
                        {
                            if (!string.IsNullOrWhiteSpace(model.Receiver))
                            {
                                model.Receiver = model.Receiver.ToUpper().Trim();
                                var user3 = await userManager.FindByNameAsync(model.Receiver);
                                if (user3 != null)
                                {
                                    found.Receiver = model.Receiver;
                                    found.ReceiverName = user3.FullName;
                                }
                                else
                                {
                                    return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Receiver));
                                }
                            }
                        }
                    }
                    catch { }

                    //#2save
                    found.Sender = model.Sender;
                    //
                    found.ExpressCompany = model.ExpressCompany;
                    found.ParcelCode = model.ParcelCode;
                    if (found.OutReceiptDate.Date != model.OutReceiptDate.Date)
                    {
                        TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)
                        found.OutReceiptDate = model.OutReceiptDate.Date + ts;
                    }
                    found.ExpressType = model.ExpressType;
                    found.SenderAddress = model.SenderAddress;
                    found.DepartReceiving = model.DepartReceiving;
                    found.RecipientsOnParcel = model.RecipientsOnParcel;
                    found.ReceiverDate = model.ReceiverDate;
                    //
                    found.IsPrivate = model.IsPrivate;

                    found.Status = model.Status;
                    if (model.Status == ExpressStatus.Success)
                        found.ReceiverDate = DateTime.Now;

                    await db.SaveChangesAsync();
                    //notify
                    var users = db.Users.Where(t =>
                    ((found.Status == ExpressStatus.PersonnelReturn || found.Status == ExpressStatus.Success) && t.UserName == found.Creator)
                    || (found.Status == ExpressStatus.Pending && t.UserName == found.Receiver));
                    if (users.Any())
                    {
                        await SendNotificationAsync("FHS Bưu kiện nhận",
                             string.Format("{0} {1} đã cập nhật đơn code:{2} （有人更新了一個單）", CurrentUser.UserName, CurrentUser.FullName, found.Code),
                             string.Format("send/{0}", found.Code),
                             users.Select(t => t.Id).ToArray());
                        //send note
                        string to = string.Join(",", users.Select(t => t.UserName + "@vnfpg"));
                        string content = string.Format("<b>{0} {1} đã cập nhật đơn code:{2}</b><br/>- Step 1: Open FHS VN <br/>- Step 2: search code <code>{2}</code>", CurrentUser.UserName, CurrentUser.FullName, found.Code);
                        await SendNoteAsync(to, "FHS Bưu kiện nhận " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), content);
                    }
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
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 10 || t.RoleId == 11);
                var found = await db.ManagerReceives.FirstOrDefaultAsync(t => t.Code == code);

                var isAllow = admin || (found.Creator == CurrentUser.UserName && found.CreateDate >= DateTime.Now.AddDays(-7));

                if (found != null && isAllow)
                {
                    db.ManagerReceives.Remove(found);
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

        [HttpPost("status")] //cập nhật trạng thái
        public async Task<IActionResult> UpdateStatus([FromBody] ManagerReceive model)
        {
            try
            {
                var found = await db.ManagerReceives.FirstOrDefaultAsync(t => t.Code == model.Code);

                if (found != null)
                {
                    found.Status = model.Status;
                    if (model.Status == ExpressStatus.Success)
                    {
                        found.ReceiverDate = DateTime.Now;
                        if (string.IsNullOrWhiteSpace(found.Receiver))
                        {
                            found.Receiver = CurrentUser.UserName;
                            found.ReceiverName = CurrentUser.FullName;
                        }
                    }

                    await db.SaveChangesAsync();
                    //notify
                    var users = db.Users.Where(t =>
                    ((found.Status == ExpressStatus.PersonnelReturn || found.Status == ExpressStatus.Success) && t.UserName == found.Creator)
                    || (found.Status == ExpressStatus.Pending && t.UserName == found.Receiver));
                    if (users.Any())
                    {
                        await SendNotificationAsync("FHS Bưu kiện nhận",
                             string.Format("{0} {1} đã cập nhật đơn code:{2} （有人更新了一個單）", CurrentUser.UserName, CurrentUser.FullName, found.Code),
                             string.Format("send/{0}", found.Code),
                             users.Select(t => t.Id).ToArray());
                        //send note
                        string to = string.Join(",", users.Select(t => t.UserName + "@vnfpg"));
                        string content = string.Format("<b>{0} {1} đã cập nhật đơn code:{2}</b><br/>- Step 1: Open FHS VN <br/>- Step 2: search code <code>{2}</code>", CurrentUser.UserName, CurrentUser.FullName, found.Code);
                        await SendNoteAsync(to, "FHS Bưu kiện nhận " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), content);
                    }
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
                    Detail = ex
                });
            }
        }

        [HttpPost("out")] //cập nhật thông tin của nhà thầu
        public async Task<IActionResult> UpdateOuts([FromBody] ManagerReceive model)
        {
            try
            {
                var found = await db.ManagerReceives.FirstOrDefaultAsync(t => t.Code == model.Code);

                if (found != null)
                {
                    found.Sender = model.Sender;
                    found.SenderAddress = model.SenderAddress;
                    found.DepartReceiving = model.DepartReceiving;
                    found.RecipientsOnParcel = model.RecipientsOnParcel;
                    found.Status = model.Status;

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
                    Detail = ex
                });
            }
        }

        [HttpGet("detail/{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var found = await db.ManagerReceives.FirstOrDefaultAsync(t => t.Code == code);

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

        public IQueryable<ManagerReceive> GetDataExcel(int page = 1, int pageSize = 50,
                                string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
                                ExpressStatus status = ExpressStatus.Success)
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
                var query = db.ManagerReceives.Where(t => t.Status == status
                && from.Value.Date <= t.OutReceiptDate.Date && t.OutReceiptDate.Date <= to.Value.Date).AsNoTracking();

                return query;
            }
            catch
            {
                return null;
            }
        }
        [HttpGet("excelData")]
        public async Task<IActionResult> ExcelData(int page = 1, int pageSize = 50,
                        string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
                        ExpressStatus status = ExpressStatus.Success)
        {
            try
            {
                var query = GetDataExcel(page, pageSize, search, code, creator, from, to, status);
                if (!query.Any())
                {
                    return Ok(new
                    {
                        Notify = "Không có dữ liệu để xuất",
                        Status = status,
                        DateFrom = from,
                        DateTo = to
                    });
                }
                var total = await query.CountAsync();
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerReceive(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await ExcelData(page - 1, pageSize, search, code, creator, from, to, status);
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
                string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
                ExpressStatus status = ExpressStatus.Success)
        {
            try
            {
                // var date = DateTime.Now.Date;//neu khong co thi lay ngay hien tai
                // if (!string.IsNullOrEmpty(dateSend))
                // {
                //     date = DateTime.Parse(dateSend);
                // }

                var query = GetDataExcel(page, pageSize, search, code, creator, from, to, status).ToList();
                if (query.Count == 0)
                {
                    return Ok(new
                    {
                        Notify = "Không có dữ liệu để xuất",
                        Status = status,
                        DateFrom = from,
                        DateTo = to
                    });
                }
                //department
                var departs = db.ManagerDepartments.ToList();

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " Report Receive.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report department FHS");


                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:I2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A2:I2").Style.Border.BottomBorderColor = XLColor.Gray;
                        worksheet.Range("A4:I4").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A4:I4").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 4) + ":I" + (query.Count + 4)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 4) + ":I" + (query.Count + 4)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("I3:I" + (query.Count + 4)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("I3:I" + (query.Count + 4)).Style.Border.RightBorderColor = XLColor.Gray;

                        //thin title
                        worksheet.Range("A3:I4").Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:I4").Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("C3:H3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("C3:H3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        //title
                        worksheet.Range("A1:I1").Merge();
                        worksheet.Range("B2:I2").Merge();
                        worksheet.Range("A3:A4").Merge();
                        worksheet.Range("B3:B4").Merge();
                        worksheet.Range("C3:C4").Merge();
                        worksheet.Range("D3:D4").Merge();
                        worksheet.Range("E3:E4").Merge();
                        worksheet.Range("F3:G3").Merge(); //2o
                        worksheet.Range("H3:H4").Merge();
                        worksheet.Range("I3:I4").Merge();

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 18;
                        worksheet.Column(3).Width = 18;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 20;
                        worksheet.Column(6).Width = 18;
                        worksheet.Column(7).Width = 18;
                        worksheet.Column(8).Width = 17;
                        worksheet.Column(9).Width = 25;

                        worksheet.Row(3).Height = 50;

                        worksheet.Range("A1:A26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("B3:B26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("C3:C26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("E3:E26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("G3:G26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        worksheet.Range("A3:I4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A3:I4").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        //center content
                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B3:B26").Style.Font.FontName = "台塑體";
                        worksheet.Range("B3:B26").Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "DỮ LIỆU NHẬN BƯU KIỆN";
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

                        var r3 = worksheet.Cells("A3");
                        r3.Value = "項次 ";//"項文";
                        r3.Style.Font.FontName = "台塑體";
                        r3.Style.Font.FontSize = 12;


                        var b3 = worksheet.Cells("B3");
                        b3.Value = "Ngày tháng \n日期"; // "廠處別";
                        b3.Style.Font.FontName = "台塑體";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        //b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Justify);

                        var c3 = worksheet.Cells("C3");
                        c3.Value = "Mã số bưu kiện\n郵件編號";
                        c3.Style.Font.FontName = "台塑體";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;

                        var d3 = worksheet.Cells("D3");
                        d3.Value = "Địa chỉ gửi bưu kiện\n寄件地址";
                        d3.Style.Font.FontName = "台塑體";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;

                        var e3 = worksheet.Cells("E3");
                        e3.Value = "Loại bưu kiện (trong nước/nước ngoài)\n種類（國內/外)";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;

                        var f3 = worksheet.Cells("F3");
                        f3.Value = "Mã nhân viên xác nhận nhận văn kiện\n人員代號確認收件";
                        f3.Style.Font.FontName = "台塑體";
                        f3.Style.Font.FontSize = 12;
                        f3.Style.Alignment.WrapText = true;
                        //
                        var f4 = worksheet.Cells("F4");
                        f4.Value = "Mã nhân viên \n人員代號";
                        f4.Style.Font.FontName = "台塑體";
                        f4.Style.Font.FontSize = 12;
                        f4.Style.Alignment.WrapText = true;
                        var g4 = worksheet.Cells("G4");
                        g4.Value = "Họ tên \n人員代號";
                        g4.Style.Font.FontName = "台塑體";
                        g4.Style.Font.FontSize = 12;
                        g4.Style.Alignment.WrapText = true;
                        g4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        g4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var h3 = worksheet.Cells("H3");
                        h3.Value = "Thời gian nhận văn kiện\n收件時間";
                        h3.Style.Font.FontName = "台塑體";
                        h3.Style.Font.FontSize = 12;
                        h3.Style.Alignment.WrapText = true;


                        var i3 = worksheet.Cells("I3");
                        i3.Value = "Ghi chú \n備註";
                        i3.Style.Font.FontName = "台塑體";
                        i3.Style.Font.FontSize = 12;
                        i3.Style.Alignment.WrapText = true;

                        //Content
                        var startRow = 3;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].OutReceiptDate.ToString("yyyy-MM-dd");
                            worksheet.Cell(endRow, 3).Value = query[index - 1].ParcelCode;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].ExpressCompany;
                            worksheet.Cell(endRow, 5).Value = (query[index - 1].ExpressType == ExpressType.Domestic) ? "Trong nước/國內" : "Nước ngoài/國外";
                            worksheet.Cell(endRow, 6).Value = query[index - 1].Receiver;
                            worksheet.Cell(endRow, 7).Value = query[index - 1].ReceiverName;
                            worksheet.Cell(endRow, 8).Value = query[index - 1].ReceiverDate.ToString("yyyy-MM-dd HH:mm");
                            worksheet.Cell(endRow, 9).Value = query[index - 1].Note;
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