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
    public class HrCardsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 150, string search = "")
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                var query = db.HrCards.Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.UserName.Contains(search) || t.FullName.Contains(search)
                || t.CardNumber.Contains(search)
                || t.Creator.Contains(search) || t.CreatorName.Contains(search)
                || t.Updater.Contains(search) || t.UpdaterName.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.CardStartDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatHrCard(query).ToListAsync();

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
                var query = db.HrCards.Where(t => t.Id == id).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatHrCard(query).ToListAsync()).FirstOrDefault());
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

        [HttpGet("getUser")]
        public async Task<IActionResult> GetUser(string userName)
        {
            try
            {
                var found = await db.Users.FirstOrDefaultAsync(t => t.UserName == userName);
                if (found != null)
                {
                    return Ok(new
                    {
                        UserName = userName,
                        FullName = found.FullName,
                        DepartmentCode = found.DepartmentCode,
                        DepartmentName = found.DepartmentName,
                        CompanyCode = found.CompanyCode,
                        PhoneNumber = found.PhoneNumber
                    });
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

        [HttpGet("send")]
        public async Task<IActionResult> SendNotify(string content = "đây là tin báo test", int id = 2, bool multi = false)
        {
            try
            {
                if (multi)
                {
                    var notifies = new List<NotifyDto>
                        {
                            new NotifyDto { Body = "這是推播通知編號01。", UserName = "VNW0014502" },
                            new NotifyDto { Body = "這是推播通知編號01。", UserName = "VNW0012055" },
                            new NotifyDto { Body = "這是推播通知編號01。", UserName = "VNW0001857" },
                            new NotifyDto { Body = "這是推播通知編號01。", UserName = "VNW0014300" },
                        };
                    for (int i = 2; i < 70; i++)
                    {
                        notifies.Add(new NotifyDto { Body = i + "這是推播通知編號VNW0014502", UserName = "VNW0001243" });
                        notifies.Add(new NotifyDto { Body = i + "這是推播通知編號VNW0014300", UserName = "VNW0014300" });
                        notifies.Add(new NotifyDto { Body = i + "這是推播通知編號VNW0012055", UserName = "VNW0012055" });
                        notifies.Add(new NotifyDto { Body = i + "這是推播通知編號VNW0001857", UserName = "VNW0001857" });
                    }
                    await SendNotificationMultiAsync(notifies);
                }
                else
                    await SendNotificationAsync("FHS-VN Notify",
                                            string.Format(content),
                                            "link/id",
                                            new[] { id });
                return Ok(new
                {
                    Message = "Send notification success!",
                    Date = DateTime.Now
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

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] HrCard model)
        {
            try
            {
                var found = await db.HrCards.FirstOrDefaultAsync(t => t.CardNumber == model.CardNumber && t.StatusCard != StatusCard.EndCard);

                if (found != null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "CardNumber",
                        message = string.Format("Mã {0} đã được {1} sử dụng.", found.CardNumber, found.UserName)
                    });
                }

                var found2 = await db.HrCards.FirstOrDefaultAsync(t => t.UserName == model.UserName && t.CardStartDate.Date == model.CardStartDate.Date);
                if (found2 != null)
                {
                    return Error(new
                    {
                        error = true,
                        field = "CardStartDate",
                        message = string.Format("Mã {0} đã được mượn thẻ ngày {1} rồi.", found.UserName, model.CardStartDate.ToString("yyyy-MM-dd HH:mm"))
                    });
                }

                if (string.IsNullOrWhiteSpace(model.UserName))
                {
                    return Error(new
                    {
                        error = true,
                        field = "UserName",
                        message = "Cần nhập VNW của người mượn thẻ"
                    });
                }

                if (string.IsNullOrWhiteSpace(model.DepartmentCode))
                {
                    return Error(new
                    {
                        error = true,
                        field = "DepartmentCode",
                        message = "Cần nhập mã bộ phận của người mượn thẻ"
                    });
                }

                if (string.IsNullOrWhiteSpace(model.CardNumber))
                {
                    return Error(new
                    {
                        error = true,
                        field = "CardNumber",
                        message = "Cần nhập mã thẻ tạm"
                    });
                }

                //throw new Exception();
                db.HrCards.Add(new HrCard
                {
                    UserName = model.UserName,
                    FullName = model.FullName,
                    CardNumber = model.CardNumber,
                    CompanyCode = model.CompanyCode,
                    DepartmentCode = model.DepartmentCode,
                    DepartmentName = model.DepartmentName,
                    //
                    Creator = CurrentUserName,
                    CreatorName = CurrentUser.FullName,
                    //
                    ReasonCard = model.ReasonCard,
                    // Updater = model.Updater,
                    // UpdaterName = model.UpdaterName,
                    Description = model.Description,
                    StatusCard = model.StatusCard,
                    PhoneNumber = model.PhoneNumber,
                    //HrSeen = "",
                    //
                    CardStartDate = model.CardStartDate,
                    CardEndDate = model.CardStartDate,// model.CardEndDate, (end chưa cần nhập lúc này, nếu bằng start thì coi như là chưa nhập)
                    CreateDate = DateTime.Now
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
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] HrCard model)
        {
            try
            {
                var found = db.HrCards.FirstOrDefault(t => t.Id == id);

                if (found != null)
                {
                    found.Updater = CurrentUserName;
                    found.UpdaterName = CurrentUser.FullName;
                    found.StatusCard = StatusCard.EndCard;
                    found.CardEndDate = model.CardEndDate;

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

        [HttpPost("hrSeen/{id}")]
        public async Task<IActionResult> UpdateHrSeen(int id)
        {
            try
            {
                var found = db.HrCards.FirstOrDefault(t => t.Id == id);

                if (found != null)
                {
                    found.HrSeen = CurrentUserName;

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
                var admin = User.IsInRole("Administrators");
                var user = CurrentUser; //null or UserName
                var found = db.HrCards.Where(t => t.Id == id).FirstOrDefault();
                if (found != null)
                {
                    if (!(admin || CurrentUserName == found.Creator))
                    {
                        return Error("Bạn không có quyền để xóa");
                    }
                    if (found.StatusCard == StatusCard.EndCard)
                    {
                        return Error("Đơn này đã duyệt kế thúc, không thể xóa!");
                    }
                    db.HrCards.Remove(found);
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

                var query = db.HrCards.Where(t => from.Value.Date <= t.CardStartDate.Date && t.CardStartDate.Date <= to.Value.Date).ToList();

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

                        worksheet.Cell(endRow, 1).Value = (query[index - 1].CardStartDate).ToString("yyyy/MM/dd HH:mm");
                        worksheet.Cell(endRow, 2).Value = query[index - 1].UserName;
                        worksheet.Cell(endRow, 3).Value = query[index - 1].FullName;
                        worksheet.Cell(endRow, 4).Value = query[index - 1].CardNumber;
                        worksheet.Cell(endRow, 5).Value = (query[index - 1].ReasonCard == ReasonCard.A ? "A.Quên mang thẻ\nA.識別證忘攜帶" : query[index - 1].ReasonCard == ReasonCard.B ? "B.Mất, hư thẻ\nB.識別證遺失" : "C.Thẻ không thể sử dụng được\nC.識別證無法使用");
                        worksheet.Cell(endRow, 6).Value = (query[index - 1].CardEndDate).ToString("yyyy/MM/dd HH:mm");
                        worksheet.Cell(endRow, 7).Value = string.Format("'{0}", query[index - 1].PhoneNumber);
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