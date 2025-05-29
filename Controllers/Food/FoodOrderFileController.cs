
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
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using PdfSharpCore.Fonts;


namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/foodFiles")]
    //[ApiController]
    public class FoodOrderFileController : BaseController
    {
        [HttpGet("excelOrderByPlace")]
        public async Task<IActionResult> ExportExcel(DateTime? myDate = null,
              MealType? mealType = null, ActionType? actionType = null, StatusOrder? status = null,
              string placeCode = "")
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if (!(admin || adminDepart))
                // {
                //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                // }
                if (!myDate.HasValue)
                {
                    myDate = (DateTime.Now);
                }

                var query = FormatFoodOrderUserByPlace(myDate.Value.ToString("yyyy-MM-dd"),
                (mealType == MealType.Breakfast ? 1 : mealType == MealType.Lunch ? 2 : 3), placeCode).ToList();
                if (query.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        myDate = myDate,
                        mealType = mealType
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Order.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        worksheet.Range("A" + (query.Count + 1) + ":G" + (query.Count + 1)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 1) + ":G" + (query.Count + 1)).Style.Border.BottomBorderColor = XLColor.Gray;
                        // worksheet.Range("A" + (query.Count + 3) + ":G" + (query.Count + 3)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        // worksheet.Range("A" + (query.Count + 3) + ":G" + (query.Count + 3)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A1:G" + (query.Count + 1)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A1:G" + (query.Count + 1)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("G1:G" + (query.Count + 1)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("G1:G" + (query.Count + 1)).Style.Border.RightBorderColor = XLColor.Gray;


                        //căn giữa ngang 
                        worksheet.Column(1).Width = 18;
                        worksheet.Column(2).Width = 20;
                        worksheet.Column(3).Width = 18;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 10;
                        worksheet.Column(6).Width = 10;
                        worksheet.Column(7).Width = 10;

                        //worksheet.Row(3).Height = 50;

                        //center content
                        worksheet.Range("A2:F" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A2:F" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("D2:D" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("D2:D" + (query.Count + 3)).Style.Font.FontSize = 12;

                        worksheet.Range("F2:F" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("F2:F" + (query.Count + 3)).Style.Font.FontSize = 12;

                        var a3 = worksheet.Cells("A1");
                        a3.Value = "LogTime";//"項文";
                        a3.Style.Font.FontName = "Times New Roman";
                        a3.Style.Font.FontSize = 12;
                        a3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        a3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        a3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");


                        var b3 = worksheet.Cells("B1");
                        b3.Value = "CardNo"; // Ngày đặt\n訂購日期
                        b3.Style.Font.FontName = "Times New Roman";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        b3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var c3 = worksheet.Cells("C1");
                        c3.Value = "PsnNo"; //Mã đơn \n代碼訂單
                        c3.Style.Font.FontName = "Times New Roman";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;
                        c3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        c3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var d3 = worksheet.Cells("D1");
                        d3.Value = "PsnName"; //Nhân viên\n人員代號
                        d3.Style.Font.FontName = "Times New Roman";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;
                        d3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        d3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        d3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var e3 = worksheet.Cells("E1");
                        e3.Value = "PlaceCode";
                        e3.Style.Font.FontName = "Times New Roman";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        e3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        e3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        e3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var f1 = worksheet.Cells("F1");
                        f1.Value = "PlaceName"; //Thành tiền\n支付
                        f1.Style.Font.FontName = "Times New Roman";
                        f1.Style.Font.FontSize = 12;
                        f1.Style.Alignment.WrapText = true;
                        f1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        f1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        f1.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var g1 = worksheet.Cells("G1");
                        g1.Value = "Money"; //Thành tiền\n支付
                        g1.Style.Font.FontName = "Times New Roman";
                        g1.Style.Font.FontSize = 12;
                        g1.Style.Alignment.WrapText = true;
                        g1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        g1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        g1.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        //

                        //Content
                        var startRow = 1;
                        var endRow = 1;
                        string cardNo = "3200";
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + startRow;
                            var userName = query[index - 1].UserName;
                            var cardNoFull = string.IsNullOrWhiteSpace(query[index - 1].CardNo) ? string.Format("{0}{1}0", cardNo, userName.Remove(0, 3)) : query[index - 1].CardNo;
                            worksheet.Cell(endRow, 1).Value = string.Format("'{0} {1}", query[index - 1].OrderDate.ToString("yyyy-MM-dd"), query[index - 1].DiningTime);
                            worksheet.Cell(endRow, 2).Value = string.Format("'{0}", cardNoFull);
                            worksheet.Cell(endRow, 3).Value = query[index - 1].UserName;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].FullName;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].PlaceCode;
                            worksheet.Cell(endRow, 6).Value = query[index - 1].PlaceNameTw;
                            worksheet.Cell(endRow, 7).Value = query[index - 1].Total;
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

        /// <summary>
        /// Xuất temp cho nhà ăn (NA)
        /// </summary>
        /// <param name="myDate"></param>
        /// <param name="to"></param>
        /// <param name="mealType"></param>
        /// <param name="actionType"></param>
        /// <param name="status"></param>
        /// <param name="supplierCode"></param>
        /// <returns></returns>
        [HttpGet("pdfListOne")]
        public async Task<IActionResult> ExportPdfSingleV2(DateTime? myDate = null, DateTime? to = null,
                                    int mealType = 2, ActionType? actionType = null, int status = 2, string supplierCode = "NA")
        {
            try
            {
                if (!myDate.HasValue)
                    myDate = DateTime.Now;

                var groupedBills = FormatFoodOrderNhaAnSQL2V2(myDate.Value.ToString("yyyy-MM-dd"), mealType, status, supplierCode).ToList();

                if (groupedBills.Count == 0)
                {
                    return Error(new
                    {
                        Message = "Không có dữ liệu để xuất.",
                        myDate = myDate
                    });
                }

                // // ✅ Gom nhóm lại để loại bỏ trùng do nhân bản Quantity
                // var groupedBills = billsRaw
                //     .GroupBy(b => new { b.Code, b.UserName })
                //     .Select(g =>
                //     {
                //         var first = g.First();
                //         first.FoodNamesVi = string.Join("; ", g.Select(x => x.FoodNamesVi).Distinct());
                //         return first;
                //     }).ToList();

                PdfDocument document = new PdfDocument();
                double pageWidth = XUnit.FromInch(3.25);
                int marginLeft = 15;
                int initialYPosition = 5;

                XFont fontTitle = new XFont("Times New Roman", 10, XFontStyle.Bold);
                XFont fontContent = new XFont("Times New Roman", 12, XFontStyle.Regular);

                List<string> SplitTextToFit(string text, XFont font, XGraphics gfx, double maxWidth)
                {
                    List<string> lines = new List<string>();
                    string[] words = text.Split(' ');
                    string currentLine = "";

                    foreach (var word in words)
                    {
                        string testLine = (currentLine.Length == 0) ? word : currentLine + " " + word;
                        var size = gfx.MeasureString(testLine, font);

                        if (size.Width > maxWidth)
                        {
                            lines.Add(currentLine);
                            currentLine = word;
                        }
                        else
                        {
                            currentLine = testLine;
                        }
                    }

                    if (!string.IsNullOrEmpty(currentLine))
                    {
                        lines.Add(currentLine);
                    }

                    return lines;
                }

                PdfPage tempPage = document.AddPage();
                XGraphics gfxTemp = XGraphics.FromPdfPage(tempPage);

                int totalPages = 0;

                foreach (var bill in groupedBills)
                {
                    int yPosition = initialYPosition;

                    // ✅ Tách trước & tính dòng một lần duy nhất
                    var foodItems = bill.FoodNamesVi?.Split(';') ?? Array.Empty<string>();
                    var allLines = new List<List<string>>();
                    int totalLines = 8; // thông tin đầu

                    foreach (var item in foodItems)
                    {
                        var lines = SplitTextToFit(item.Trim(), fontContent, gfxTemp, pageWidth - 2 * marginLeft);
                        allLines.Add(lines);
                        totalLines += lines.Count;
                    }

                    double pageHeight = initialYPosition + (totalLines * 12) + 30; // Điều chỉnh độ cao của trang

                    PdfPage pdfPage = document.AddPage();
                    pdfPage.Width = pageWidth;
                    pdfPage.Height = XUnit.FromPoint(pageHeight);

                    XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

                    var typeMealName = (bill.MealType == 1) ? "Bữa sáng" :
                                       (bill.MealType == 2) ? "Bữa trưa" : "Bữa tối";

                    gfx.DrawString($"Mã NV: {bill.UserName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Tên NV: {bill.FullName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Ngày: {bill.OrderDate:yyyy-MM-dd} {bill.DiningTime}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Bữa ăn: {typeMealName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Địa điểm: {bill.PlaceCode}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;

                    gfx.DrawString("Món ăn:", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;

                    foreach (var lines in allLines)
                    {
                        foreach (var line in lines)
                        {
                            gfx.DrawString(line, fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                            yPosition += 12;
                        }
                    }

                    yPosition += 15;
                    totalPages++; // Đếm số trang đã tạo
                }

                document.Pages.Remove(tempPage);

                MemoryStream stream = new MemoryStream();
                document.Save(stream, false);
                stream.Position = 0;

                Console.WriteLine($"Tổng số trang đã tạo: {totalPages}");

                return File(stream.ToArray(), "application/pdf", $"thermal-order-list-{DateTime.Now:yyyy-MM-dd-HHmm}.pdf");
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

        [HttpGet("pdfListOne2")]
        public async Task<IActionResult> ExportPdfSingle(DateTime? myDate = null, DateTime? to = null,
                                                int mealType = 2, ActionType? actionType = null, int status = 2, string supplierCode = "NA")
        {
            try
            {
                // Kiểm tra ngày, nếu không có thì sử dụng ngày hiện tại
                if (!myDate.HasValue)
                    myDate = DateTime.Now;

                // Lấy danh sách hóa đơn theo ngày và loại bữa ăn
                var bills = FormatFoodOrderNhaAnSQL2(myDate.Value.ToString("yyyy-MM-dd"), mealType, status, supplierCode).ToList();

                // Kiểm tra nếu không có dữ liệu để xuất
                if (bills.Count == 0)
                {
                    return Error(new
                    {
                        Message = "Không có dữ liệu để xuất.",
                        myDate = myDate
                    });
                }

                // Tạo tài liệu PDF mới
                PdfDocument document = new PdfDocument();
                double pageWidth = XUnit.FromInch(3.25);
                int marginLeft = 15;
                int initialYPosition = 5;

                XFont fontTitle = new XFont("Times New Roman", 10, XFontStyle.Bold);
                XFont fontContent = new XFont("Times New Roman", 12, XFontStyle.Regular);

                // Phương thức chia đoạn văn bản thành nhiều dòng để phù hợp với chiều rộng
                List<string> SplitTextToFit(string text, XFont font, XGraphics gfx, double maxWidth)
                {
                    List<string> lines = new List<string>();
                    string[] words = text.Split(' ');
                    string currentLine = "";

                    foreach (var word in words)
                    {
                        string testLine = (currentLine.Length == 0) ? word : currentLine + " " + word;
                        var size = gfx.MeasureString(testLine, font);

                        if (size.Width > maxWidth)
                        {
                            lines.Add(currentLine);
                            currentLine = word;
                        }
                        else
                        {
                            currentLine = testLine;
                        }
                    }

                    if (!string.IsNullOrEmpty(currentLine))
                    {
                        lines.Add(currentLine);
                    }

                    return lines;
                }

                // Tạo trang tạm thời để đo chiều cao nội dung, sau đó xóa trang này
                PdfPage tempPage = document.AddPage();
                XGraphics gfxTemp = XGraphics.FromPdfPage(tempPage);

                foreach (var bill in bills)
                {
                    int yPosition = initialYPosition;
                    int lineCount = 8;

                    // Tính số dòng cần thiết cho từng món ăn
                    var foodItems = bill.FoodNamesVi?.Split(';') ?? new string[0];
                    foreach (var item in foodItems)
                    {
                        lineCount += SplitTextToFit(item, fontContent, gfxTemp, pageWidth - 2 * marginLeft).Count;
                    }

                    // Tính chiều cao trang PDF dựa trên số dòng
                    double pageHeight = initialYPosition + (lineCount * 10) + 30;

                    // Tạo trang mới cho mỗi hóa đơn
                    PdfPage pdfPage = document.AddPage();
                    pdfPage.Width = pageWidth;
                    pdfPage.Height = XUnit.FromPoint(pageHeight);

                    XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

                    // Thông tin hóa đơn
                    var typeMealName = (bill.MealType == 1) ? "Bữa sáng" : (bill.MealType == 2) ? "Bữa trưa" : "Bữa tối";
                    gfx.DrawString($"Mã NV: {bill.UserName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Tên NV: {bill.FullName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Ngày: {bill.OrderDate:yyyy-MM-dd} {bill.DiningTime}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Bữa ăn: {typeMealName}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;
                    gfx.DrawString($"Địa điểm: {bill.PlaceCode}", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;

                    // Hiển thị các món ăn
                    gfx.DrawString("Món ăn:", fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                    yPosition += 15;

                    foreach (var item in foodItems)
                    {
                        var itemLines = SplitTextToFit(item, fontContent, gfx, pdfPage.Width - 2 * marginLeft);

                        foreach (var line in itemLines)
                        {
                            gfx.DrawString(line, fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - marginLeft, 10), XStringFormats.TopLeft);
                            yPosition += 12;
                        }
                    }

                    yPosition += 15; // Khoảng cách giữa các hóa đơn
                }

                // Xóa trang tạm thời sau khi đo xong
                document.Pages.Remove(tempPage);

                // Lưu tài liệu vào MemoryStream và trả về kết quả dưới dạng file PDF
                MemoryStream stream = new MemoryStream();
                document.Save(stream, false);
                stream.Position = 0;

                return File(stream.ToArray(), "application/pdf", $"thermal-order-list-{DateTime.Now:yyyy-MM-dd-HHmm}.pdf");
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

        /// <summary>
        /// Xuất tem cho nhà khách (EE)
        /// </summary>
        /// <param name="myDate"></param>
        /// <param name="mealType"></param>
        /// <param name="actionType"></param>
        /// <param name="status"></param>
        /// <param name="supplierCode"></param>
        /// <returns></returns>
        [HttpGet("pdfList")]
        public async Task<IActionResult> ExportPdfMulti(DateTime? myDate = null,
                                        int mealType = 2, ActionType? actionType = null, int status = 2, string supplierCode = "NA")
        {
            try
            {
                // Kiểm tra ngày, nếu không có thì sử dụng ngày hiện tại
                if (!myDate.HasValue)
                    myDate = DateTime.Now;
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // if (!(admin || adminDepart))
                // {
                //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                // }

                var bills = FormatFoodOrderNhaAnSQL3(myDate.Value.ToString("yyyy-MM-dd"), mealType, status, supplierCode).ToList();
                if (bills.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        myDate = myDate,
                        mealType = mealType,
                        actionType = actionType,
                        status = status,
                        supplierCode = supplierCode
                    });
                }

                // Tạo tài liệu PDF
                PdfDocument document = new PdfDocument();
                PdfPage pdfPage = document.AddPage(); // Thêm một trang mới
                XGraphics gfx = XGraphics.FromPdfPage(pdfPage);
                XFont fontTitle = new XFont("DFKai-SB", 14, XFontStyle.Bold);
                XFont fontContent = new XFont("DFKai-SB", 11, XFontStyle.Regular);

                // Vị trí dòng hiện tại trên trang
                int yPosition = 25; // cách phía mép trên của giấy
                int xPosition = 40;
                int billWidth = (int)(pdfPage.Width / 3) - 20; // Chiều rộng mỗi bill
                int initialYPosition = yPosition; // Lưu vị trí y ban đầu

                // Phương thức chia chuỗi thành nhiều dòng nếu quá dài
                List<string> SplitTextToFit(string text, XFont font, XGraphics gfx, double maxWidth)
                {
                    List<string> lines = new List<string>();
                    string[] words = text.Split(' ');
                    string currentLine = "";

                    foreach (var word in words)
                    {
                        string testLine = (currentLine.Length == 0) ? word : currentLine + " " + word;
                        var size = gfx.MeasureString(testLine, font);

                        if (size.Width > maxWidth)
                        {
                            lines.Add(currentLine);
                            currentLine = word;
                        }
                        else
                        {
                            currentLine = testLine;
                        }
                    }

                    if (!string.IsNullOrEmpty(currentLine))
                    {
                        lines.Add(currentLine);
                    }

                    return lines;
                }

                for (int i = 0; i < bills.Count; i++)
                {
                    var bill = bills[i];

                    // Kiểm tra nếu cần thêm trang mới
                    if (yPosition > pdfPage.Height - 100)
                    {
                        // Thêm trang mới vào tài liệu
                        pdfPage = document.AddPage();
                        gfx = XGraphics.FromPdfPage(pdfPage);
                        yPosition = 25; // Đặt lại vị trí dòng cho trang mới
                        xPosition = 40; // Đặt lại vị trí cột cho trang mới
                    }

                    var typeMealName = (bill.MealType == 1) ? "早餐" : (bill.MealType == 2) ? "午餐" : "晚餐";
                    var placeName = (bill.ActionType == 1) ? "內用招待所" : "外帶";

                    var products = string.Format("菜名： {0}", bill.FoodNamesTw);
                    // var products = string.Join(", ", bill.Details.Select(t => t.Food.NameTw).ToList());
                    // products = bill.Details.Count > 1 ? string.Format("菜名： {0}", products) : string.Format("菜名：{0}", products);

                    // if (bill.Place != null && !bill.Place.IsDefault)
                    // {
                    //     placeName = string.Format("{0}{1}", bill.Place.Code, bill.Place.NameTw);
                    // }
                    if (bill.MealType == 2)
                        placeName = string.Format("{0}{1}", bill.PlaceCode, bill.PlaceNameTw);

                    // Vẽ thông tin hóa đơn
                    gfx.DrawString($"人員代號：{bill.UserName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18; // Giảm khoảng cách giữa các dòng
                    gfx.DrawString($"姓名：{bill.FullNameTw}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"日期：{bill.OrderDate.ToString("yyyy-MM-dd")} {bill.DiningTime}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"餐別：{typeMealName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;
                    gfx.DrawString($"用餐地點：{placeName}", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                    yPosition += 18;

                    // Chia sản phẩm thành nhiều dòng nếu quá dài
                    var productLines = SplitTextToFit(products, fontContent, gfx, billWidth);
                    foreach (var line in productLines)
                    {
                        gfx.DrawString(line, fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);
                        yPosition += 18;
                    }

                    gfx.DrawString($"-----------------", fontContent, XBrushes.Black, new XRect(xPosition, yPosition, billWidth, 20), XStringFormats.TopLeft);

                    // Tăng dòng trống giữa các bill
                    yPosition += 18;

                    // Điều chỉnh vị trí x cho bill tiếp theo
                    if ((i + 1) % 3 == 0)
                    {
                        yPosition += 18; // Giảm khoảng cách giữa các dòng bill
                        xPosition = 40; // Đặt lại vị trí x
                    }
                    else
                    {
                        yPosition -= 126; // Đặt lại yPosition cho dòng tiếp theo
                        xPosition += billWidth + 20; // Di chuyển vị trí x cho bill tiếp theo
                    }
                }

                // Lưu tài liệu PDF vào memory stream
                MemoryStream stream = new MemoryStream();
                document.Save(stream, false);
                stream.Position = 0;

                // Trả về tệp PDF dưới dạng phản hồi HTTP
                return File(stream.ToArray(), "application/pdf", $"order-list-{DateTime.Now.ToString("yyyy-MM-dd-HHmm")}.pdf");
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

        /// <summary>
        /// BẢNG KÊ CHI TIẾT  SUẤT ĂN 
        /// </summary>
        /// <returns></returns>
        [HttpGet("excelReportSumFHS")]
        public async Task<IActionResult> ExportExcelReportSumFHS(DateTime? from = null, DateTime? to = null, int mealType = 2, string supplierCode = "NA")
        {
            try
            {

                if (!from.HasValue)
                {
                    from = (DateTime.Now);
                }
                if (!to.HasValue)
                {
                    to = (DateTime.Now);
                }

                var query = FormatFoodOrderReportSumFHS(from.Value.ToString("yyyy-MM-dd"), to.Value.ToString("yyyy-MM-dd"), mealType, supplierCode).ToList();
                if (query.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        from = from,
                        to = to,
                        mealType = mealType
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = string.Format("bc-tong-hop-doanh-nghiep_{0}-{1}_Công ty TNHH gang thép Hưng Nghiệp Formosa Hà Tĩnh (FHS).xlsx", from.Value.ToString("dd/MM/yyyy"), to.Value.ToString("dd/MM/yyyy"));
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        worksheet.Range("A7:F7").Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A7:F7").Style.Border.TopBorderColor = XLColor.Gray;

                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A7:F" + (query.Count + 8)).Style.Border.RightBorderColor = XLColor.Gray;

                        //thin bottom
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.LeftBorderColor = XLColor.Gray;
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.RightBorderColor = XLColor.Gray;
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range(string.Format("A{0}:E{0}", query.Count + 9)).Style.Border.BottomBorderColor = XLColor.Gray;


                        //căn giữa ngang 
                        worksheet.Column(1).Width = 18;
                        worksheet.Column(2).Width = 30;
                        worksheet.Column(3).Width = 16;
                        worksheet.Column(4).Width = 16;
                        worksheet.Column(5).Width = 15;
                        worksheet.Column(6).Width = 15;

                        worksheet.Range("A1:F1").Merge();
                        worksheet.Range("B2:F2").Merge();
                        worksheet.Range("B3:F3").Merge();
                        worksheet.Range("A4:F4").Merge();
                        worksheet.Range("A5:F5").Merge();

                        //style full
                        worksheet.Range("A1:F" + (query.Count + 12)).Style.Font.FontName = "Times New Roman";
                        worksheet.Range("A1:F3").Style.Font.FontSize = 11;
                        worksheet.Range("A1:F" + (query.Count + 12)).Style.Font.FontSize = 12;

                        //style header top
                        worksheet.Range("A1:F3").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
                        worksheet.Range("A1:F3").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A7:F8").Style.Font.FontSize = 12;

                        worksheet.Range("A7:A8").Merge();
                        worksheet.Range("B7:B8").Merge();
                        worksheet.Range("C7:C8").Merge();
                        worksheet.Range("D7:D8").Merge();
                        worksheet.Range("E7:E8").Merge();
                        worksheet.Range("F7:F8").Merge();

                        var a1 = worksheet.Cells("A1");
                        a1.Value = "Công ty TNHH Gang Thép Hưng Nghiệp Formosa Hà Tĩnh (FHS)";
                        a1.Style.Font.Bold = true;

                        var b1 = worksheet.Cells("A2");
                        b1.Value = "Địa chỉ:";

                        var c1 = worksheet.Cells("A3");
                        c1.Value = "MST:";

                        var b2 = worksheet.Cells("B2");
                        b2.Value = "Phường Kỳ Long, thị xã Kỳ Anh, Hà Tĩnh, Việt Nam, Hà Tĩnh, Việt Nam";

                        var b3 = worksheet.Cells("B3");
                        b3.Value = "false";

                        //Style Title
                        worksheet.Range(string.Format("A4:A{0}", query.Count + 9)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range(string.Format("A4:A{0}", query.Count + 9)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range(string.Format("C4:C{0}", query.Count + 9)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range(string.Format("C4:C{0}", query.Count + 9)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range(string.Format("D4:D{0}", query.Count + 9)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range(string.Format("D4:D{0}", query.Count + 9)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        worksheet.Range("A5:F5").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A5:F5").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        var a4 = worksheet.Cells("A4");
                        a4.Value = "BẢNG KÊ CHI TIẾT  SUẤT ĂN ";
                        a4.Style.Font.Bold = true;

                        var a5 = worksheet.Cells("A5");
                        a5.Value = string.Format("Từ ngày {0} đến ngày {1}", from.Value.ToString("dd-MM-yyyy"), to.Value.ToString("dd-MM-yyyy"));
                        a5.Style.Font.FontSize = 10;
                        a5.Style.Font.Italic = true;

                        //Style header table and content
                        worksheet.Range("A4:A4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A4:A4").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        worksheet.Range("A7:F7").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A7:F7").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("A7:F7").Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");
                        worksheet.Range("A7:F8").Style.Font.Bold = true;

                        var a7 = worksheet.Cells("A7");
                        a7.Value = "Ngày";

                        var b7 = worksheet.Cells("B7");
                        b7.Value = "Tên khách";

                        var c7 = worksheet.Cells("C7");
                        c7.Value = "Tên mặt hàng";

                        var d7 = worksheet.Cells("D7");
                        d7.Value = "Đvt";

                        var e7 = worksheet.Cells("E7");
                        e7.Value = "Số lượng";

                        var f7 = worksheet.Cells("F7");
                        f7.Value = "Giá trị";

                        //Content
                        decimal total = 0;
                        var startRow = 8;
                        var endRow = 1;
                        var mealNames = new List<string>() { "Bữa sáng", "Bữa trưa", "Bữa tối" };
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + startRow;
                            //worksheet.Cell(endRow, 1).Value = query[index - 1].OrderDate.ToString("dd/MM/yyyy");
                            worksheet.Cell(endRow, 1).SetValue<string>(query[index - 1].OrderDate.ToString("dd/MM/yyyy"));

                            worksheet.Cell(endRow, 2).Value = "Công ty TNHH Gang Thép Hưng Nghiệp Formosa Hà Tĩnh (FHS)";
                            worksheet.Cell(endRow, 3).Value = mealNames[query[index - 1].MealType - 1];
                            worksheet.Cell(endRow, 4).Value = "Suất ăn";
                            worksheet.Cell(endRow, 5).Value = query[index - 1].Quantity;
                            worksheet.Cell(endRow, 6).Value = query[index - 1].TotalMoney;
                            // Định dạng số cho từng ô
                            worksheet.Cell(endRow, 6).Style.NumberFormat.Format = "#,##0";
                            //
                            total += query[index - 1].Quantity;
                        }
                        // Cột 1 - Lưu chuỗi thời gian nguyên vẹn
                        worksheet.Column(1).Style.NumberFormat.SetFormat("@");

                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("A" + endRow + ":D" + endRow).Merge();

                        var tt1 = worksheet.Cells("A" + endRow);
                        tt1.Value = "TỔNG";
                        tt1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        tt1.Style.Font.Bold = true;

                        var tt2 = worksheet.Cells("E" + endRow);
                        tt2.Value = total;
                        tt2.Style.Font.Bold = true;

                        endRow = endRow + 1;
                        worksheet.Range("D" + endRow + ":E" + endRow).Merge();
                        var tt3 = worksheet.Cells("D" + endRow);
                        tt3.Value = "Ngày........tháng........năm................";
                        tt3.Style.Font.FontSize = 10;
                        tt3.Style.Font.Italic = true;

                        endRow = endRow + 1;
                        var tt4 = worksheet.Cells("B" + endRow);
                        tt4.Value = "Đại diện bên nhận cung ứng suất ăn";
                        tt4.Style.Font.Bold = true;
                        tt4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var tt5 = worksheet.Cells("B" + (endRow + 1));
                        tt5.Value = "(Ký, họ tên)";
                        tt5.Style.Font.FontSize = 10;
                        tt5.Style.Font.Italic = true;
                        tt5.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt5.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var tt6 = worksheet.Cells("D" + endRow);
                        tt6.Value = "Đại diện bên cung ứng suất ăn";
                        tt6.Style.Font.Bold = true;
                        tt6.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt6.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var tt7 = worksheet.Cells("D" + (endRow + 1));
                        tt7.Value = "(Ký, họ tên)";
                        tt7.Style.Font.FontSize = 10;
                        tt7.Style.Font.Italic = true;
                        tt7.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt7.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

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

        [HttpGet("pdfTemByPlace")]
        public async Task<IActionResult> ExportPdfTemByPlace(string myDate, string supplierCode = "NA")
        {
            try
            {
                var temData = FormatFoodTemByPlace(myDate, supplierCode).ToList();

                if (temData.Count == 0)
                {
                    return Json(new { error = true, Message = "Không có dữ liệu để xuất." });
                }

                PdfDocument document = new PdfDocument();
                double pageWidth = XUnit.FromInch(3.25);

                // Tăng lề lên gấp 3 lần
                int marginLeft = 30;  // Lề trái
                int initialYPosition = 15; // Lề trên

                XFont fontTitle = new XFont("Times New Roman", 25, XFontStyle.Bold);
                XFont fontContent = new XFont("Times New Roman", 12, XFontStyle.Regular);

                foreach (var tem in temData)
                {
                    int yPosition = initialYPosition;

                    var foodItems = tem.FoodViAndQuantity?.Split(';') ?? new string[0];
                    int totalLines = foodItems.Length + 2;

                    double pageHeight = initialYPosition + (totalLines * 18) + 40; // Điều chỉnh chiều cao theo dòng và lề

                    PdfPage pdfPage = document.AddPage();
                    pdfPage.Width = pageWidth;
                    pdfPage.Height = XUnit.FromPoint(pageHeight);

                    XGraphics gfx = XGraphics.FromPdfPage(pdfPage);

                    // Vẽ tiêu đề PlaceCode
                    gfx.DrawString(tem.PlaceCode, fontTitle, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - 2 * marginLeft, 25), XStringFormats.TopLeft);
                    yPosition += 35;

                    foreach (var item in foodItems)
                    {
                        var itemLines = SplitTextToFit2(item, fontContent, gfx, pdfPage.Width - 2 * marginLeft);
                        foreach (var line in itemLines)
                        {
                            gfx.DrawString(line, fontContent, XBrushes.Black, new XRect(marginLeft, yPosition, pdfPage.Width - 2 * marginLeft, 15), XStringFormats.TopLeft);
                            yPosition += 18;  // Tăng khoảng cách giữa các dòng
                        }
                    }
                }

                using (MemoryStream stream = new MemoryStream())
                {
                    document.Save(stream, false);
                    stream.Position = 0;
                    return File(stream.ToArray(), "application/pdf", $"tem-list-{DateTime.Now:yyyy-MM-dd-HHmm}.pdf");
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = true, Message = ex.Message, Detail = ex });
            }
        }


        // Hàm chia nhỏ văn bản cho vừa khổ giấy
        private List<string> SplitTextToFit2(string text, XFont font, XGraphics gfx, double maxWidth)
        {
            List<string> lines = new List<string>();
            string[] words = text.Split(' ');
            string currentLine = "";

            foreach (var word in words)
            {
                string testLine = (currentLine.Length == 0) ? word : currentLine + " " + word;
                var size = gfx.MeasureString(testLine, font);

                if (size.Width > maxWidth)
                {
                    lines.Add(currentLine);
                    currentLine = word;
                }
                else
                {
                    currentLine = testLine;
                }
            }

            if (!string.IsNullOrEmpty(currentLine))
            {
                lines.Add(currentLine);
            }

            return lines;
        }

        [HttpGet("excelTopFood")]
        public async Task<IActionResult> ExportExcelTopFood(DateTime? from = null, DateTime? to = null, string supplierCode = "NA")
        {
            try
            {
                // var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                // var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);
                // //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                // if (!(admin || adminDepart))
                // {
                //     return Error("你沒有權限執行此操作。(Bạn không có quyền thực hiện!)");
                // }
                if (!from.HasValue)
                {
                    from = (DateTime.Now);
                }

                if (!to.HasValue)
                {
                    to = (DateTime.Now);
                }

                var query = FormatTopFoodOfOrderDate(from.Value.ToString("yyyy-MM-dd"), to.Value.ToString("yyyy-MM-dd"), 2, supplierCode).ToList();
                if (query.Count == 0)
                {
                    return Error(new
                    {
                        Message = "沒有數據可導出。(Không có dữ liệu để xuất)",
                        from = from,
                        to = to,
                        supplierCode = supplierCode
                    });
                }

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-top-food.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        worksheet.Range("A" + (query.Count + 1) + ":F" + (query.Count + 1)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 1) + ":F" + (query.Count + 1)).Style.Border.BottomBorderColor = XLColor.Gray;
                        // worksheet.Range("A" + (query.Count + 3) + ":G" + (query.Count + 3)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        // worksheet.Range("A" + (query.Count + 3) + ":G" + (query.Count + 3)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A1:F" + (query.Count + 1)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A1:F" + (query.Count + 1)).Style.Border.LeftBorderColor = XLColor.Gray;

                        // worksheet.Range("G1:F" + (query.Count + 1)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        // worksheet.Range("G1:F" + (query.Count + 1)).Style.Border.RightBorderColor = XLColor.Gray;


                        //căn giữa ngang 
                        worksheet.Column(1).Width = 25;
                        worksheet.Column(2).Width = 20;
                        worksheet.Column(3).Width = 12;
                        worksheet.Column(4).Width = 18;
                        worksheet.Column(5).Width = 20;
                        worksheet.Column(6).Width = 10;

                        //worksheet.Row(3).Height = 50;

                        //center content
                        worksheet.Range("A2:F" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A2:B" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
                        worksheet.Range("C2:E" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        worksheet.Range("F2:F" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B2:B" + (query.Count + 3)).Style.Font.FontName = "台塑體";
                        worksheet.Range("B2:B" + (query.Count + 3)).Style.Font.FontSize = 12;

                        worksheet.Range("A2:A" + (query.Count + 3)).Style.Font.FontName = "Times New Roman";
                        worksheet.Range("A2:A" + (query.Count + 3)).Style.Font.FontSize = 12;
                        worksheet.Range("C2:F" + (query.Count + 3)).Style.Font.FontName = "Times New Roman";

                        var a3 = worksheet.Cells("A1");
                        a3.Value = "NameVi";//"項文";
                        a3.Style.Font.FontName = "Times New Roman";
                        a3.Style.Font.FontSize = 12;
                        a3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        a3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        a3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");


                        var b3 = worksheet.Cells("B1");
                        b3.Value = "NameTw"; // Ngày đặt\n訂購日期
                        b3.Style.Font.FontName = "Times New Roman";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        b3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var c3 = worksheet.Cells("C1");
                        c3.Value = "Price"; //Mã đơn \n代碼訂單
                        c3.Style.Font.FontName = "Times New Roman";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;
                        c3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        c3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var d3 = worksheet.Cells("D1");
                        d3.Value = "Quantity"; //Nhân viên\n人員代號
                        d3.Style.Font.FontName = "Times New Roman";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;
                        d3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        d3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        d3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var e3 = worksheet.Cells("E1");
                        e3.Value = "Money";
                        e3.Style.Font.FontName = "Times New Roman";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        e3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        e3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        e3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        var f3 = worksheet.Cells("F1");
                        f3.Value = "TOP";
                        f3.Style.Font.FontName = "Times New Roman";
                        f3.Style.Font.FontSize = 12;
                        f3.Style.Alignment.WrapText = true;
                        f3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        f3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        f3.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDDDDD");

                        //

                        //Content
                        var startRow = 1;
                        var endRow = 1;
                        string cardNo = "3200";
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + startRow;
                            worksheet.Cell(endRow, 1).Value = query[index - 1].NameVi;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].NameTw;
                            worksheet.Cell(endRow, 3).Value = query[index - 1].Price;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].TotalQuantity;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].TotalAmount;
                            worksheet.Cell(endRow, 6).Value = index;
                        }

                        //Tinh tong
                        endRow = endRow + 1;
                        worksheet.Range("A" + endRow + ":F" + endRow).Merge();

                        var tt1 = worksheet.Cells("A" + endRow);
                        tt1.Value = string.Format("Thời gian: từ {0} đến {1}", from.Value.ToString("yyyy-MM-dd"), to.Value.ToString("yyyy-MM-dd"));
                        tt1.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        tt1.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        //tt1.Style.Font.Bold = true;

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