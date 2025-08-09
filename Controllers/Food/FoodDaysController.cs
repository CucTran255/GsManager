using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class FoodDaysController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(
            int page = 1,
            int pageSize = 300,
            string search = "",
            DateTime? current = null,
            int typeDate = 1, //xem theo tháng = 2, xem theo tuần = 1,
            FoodDayType? foodDayType = null,
            string supplierCode = ""//nhà cung cấp
        )
        {
            try
            {
                //#1.date of week: Chỉ lấy thực đơn trong tuần. current = ngày bất kỳ trong tuần (từ th2 đến cn)
                if (!current.HasValue)
                {
                    current = DateTime.Now;
                }
                // Tính ngày đầu tuần (Thứ Hai)
                DateTime startOfWeek = current.Value.AddDays(
                    -(int)current.Value.DayOfWeek + (int)DayOfWeek.Monday
                );
                // Nếu hôm nay là Chủ Nhật, tính ngày đầu tuần bằng cách lùi lại 6 ngày
                if (current.Value.DayOfWeek == DayOfWeek.Sunday)
                {
                    startOfWeek = current.Value.AddDays(-6);
                }
                // Tính ngày cuối tuần (Chủ Nhật)
                DateTime endOfWeek = startOfWeek.AddDays(6);

                //#2.Query
                var query = db.FoodDays.Include(t => t.Food).Include(t => t.FoodSupplier).AsNoTracking();

                if (typeDate == 1)
                {
                    query = query.Where(t => startOfWeek.Date <= t.FoodDate.Date && t.FoodDate.Date <= endOfWeek.Date);
                }
                else if (typeDate == 2)
                {
                    query = query.Include(t => t.FoodSupplier).Where(t => (t.FoodDate.Year == current.Value.Year && t.FoodDate.Month == current.Value.Month));
                }
                //hoanganh-20241104
                if (foodDayType.HasValue && foodDayType.Value == FoodDayType.Other)
                {
                    supplierCode = "NA";
                    foodDayType = FoodDayType.DiningFactory;
                }
                if (supplierCode == "NL")
                {
                    supplierCode = "NL";
                    foodDayType = FoodDayType.HolidayReservation;
                }
                //hoanganh-20241025
                //NhaCungCap
                if (!string.IsNullOrWhiteSpace(supplierCode) && supplierCode != "EE")
                {
                    query = query.Where(t => t.SupplierCode == supplierCode);
                }
                else
                {
                    query = query.Where(t => string.IsNullOrWhiteSpace(t.SupplierCode) || t.SupplierCode == "EE");
                }
                if (foodDayType.HasValue && foodDayType.Value != FoodDayType.Other)
                {
                    query = query.Where(t => t.FoodDayType == foodDayType.Value);
                }

                //#Total
                var total = await query.CountAsync();
                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search) || t.Food.NameVi.Contains(search) || t.Food.NameTw.Contains(search)));

                //query = query.OrderByDescending(t => t.FoodDate);
                query = query.OrderByDescending(t => t.FoodDate.Date == current.Value.Date) // Thời gian giống current xếp đầu
                            .ThenByDescending(t => t.FoodDate.Date);                  // Sau đó sắp xếp theo mới đến cũ


                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodDay(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, current, typeDate, foodDayType, supplierCode);
                }
                return Ok(new { total = total, items = list, });
            }
            catch (Exception ex)
            {
                return Error(
                    new
                    {
                        error = true,
                        message = ex.Message,
                        ex = ex
                    }
                );
            }
        }

        [HttpGet("getListAdmin")]
        public async Task<IActionResult> GetListAdmin(
            int page = 1,
            int pageSize = 100,
            string search = "",
            DateTime? current = null,
             string supplierCode = ""//nhà cung cấp
        )
        {
            try
            {
                // //#1.date of week: Chỉ lấy thực đơn trong tuần. current = ngày bất kỳ trong tuần (từ th2 đến cn)
                // if (current.HasValue)
                // {
                //     current = DateTime.Now;
                // }

                //#2.Query
                var query = db.FoodDays.Include(t => t.Food).Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                    || t.Food.NameTw.Contains(search) || t.Food.NameVi.Contains(search)
                    || t.Food.Description.Contains(search) || t.Food.Unit.Contains(search) || t.Unit.Contains(search))
                       && ((!current.HasValue) || t.FoodDate.Date.CompareTo(current.Value.Date) == 0)).AsNoTracking();

                // //hoanganh-20241025
                // //NhaCungCap
                // if (!string.IsNullOrWhiteSpace(supplierCode) && supplierCode != "EE")
                // {
                //     query = query.Where(t => t.SupplierCode == supplierCode);
                // }
                // else
                // {
                //     query = query.Where(t => string.IsNullOrWhiteSpace(t.SupplierCode) || t.SupplierCode == "EE");
                // }

                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.FoodDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodDay(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetListAdmin(page - 1, pageSize, search, current, supplierCode);
                }
                return Ok(new { total = total, items = list, });
            }
            catch (Exception ex)
            {
                return Error(
                    new
                    {
                        error = true,
                        message = ex.Message,
                        ex = ex
                    }
                );
            }
        }

        [HttpGet("getAll")]
        public async Task<IActionResult> GetListAll(
            int page = 1,
            int pageSize = 100,
            string search = "",
            DateTime? current = null
        )
        {
            try
            {

                //#2.Query
                var query = db.FoodDays.Include(t => t.Food).Where(t =>
                (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                    || t.Food.NameTw.Contains(search) || t.Food.NameVi.Contains(search)
                    || t.Food.Description.Contains(search) || t.Food.Unit.Contains(search) || t.Unit.Contains(search))).AsNoTracking();
                if (current.HasValue)
                {
                    query = query.Where(t => t.FoodDate.Date.CompareTo(current.Value.Date) == 0).AsNoTracking();
                }
                //#Total
                var total = await query.CountAsync();

                query = query.OrderByDescending(t => t.FoodDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatFoodDay(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetListAll(page - 1, pageSize, search, current);
                }
                return Ok(new { total = total, items = list, });
            }
            catch (Exception ex)
            {
                return Error(
                    new
                    {
                        error = true,
                        message = ex.Message,
                        ex = ex
                    }
                );
            }
        }

        [HttpGet("{code}")]
        public async Task<IActionResult> Detail(string code)
        {
            try
            {
                var query = db.FoodDays.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatFoodDay(query).ToListAsync()).FirstOrDefault());
                }
                return Error("Not found");
            }
            catch (Exception ex)
            {
                return Error(new { Message = ex.Message, Detail = ex });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] FoodDay model)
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
                if (model.Quantity <= 0)
                {
                    return Error("Chưa nhập số lượng tồn");
                }

                //nếu món được nhập trùng ngày thì không cho lưu nữa
                var found = await db.FoodDays.FirstOrDefaultAsync(t => t.FoodDate.Date == model.FoodDate.Date && t.FoodId == model.FoodId);
                if (found != null)
                {
                    return Error("Món bạn nhập tương ứng với ngày được chọn đã được thêm rồi!");
                }
                if (model.SupplierCode == "NL")
                {
                    model.FoodDayType = FoodDayType.HolidayReservation;
                }
                if (model.FoodDayType == FoodDayType.HolidayReservation)
                    model.SupplierCode = "NL";

                string code = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                db.FoodDays.Add(
                    new FoodDay
                    {
                        Code = code,
                        FoodDate = model.FoodDate,
                        MealType = model.MealType,
                        FoodDayType = model.FoodDayType,
                        FoodId = model.FoodId,
                        Unit = model.Unit,
                        Price = model.Price,
                        Quantity = model.Quantity,
                        QuantityOrder = 0,
                        SupplierCode = model.SupplierCode
                    }
                );
                await db.SaveChangesAsync();
                return Success();
            }
            catch (Exception ex)
            {
                return Error(new { Message = ex.Message, Detail = ex });
            }
        }

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] FoodDay model)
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

                //nếu món được nhập trùng ngày thì không cho lưu nữa
                var foundCheck = await db.FoodDays.FirstOrDefaultAsync(t => t.Code != code && t.SupplierCode == model.SupplierCode
                && t.FoodDate.Date == model.FoodDate.Date && t.FoodId == model.FoodId);
                if (foundCheck != null)
                {
                    return Error(new { Message = "Món bạn nhập tương ứng với ngày được chọn đã được thêm rồi!", model = model, foundCheck = foundCheck });
                }

                var found = db.FoodDays.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    //found.Code = model.Code;
                    found.FoodDate = model.FoodDate;
                    //found.MealType = model.MealType;
                    //found.FoodDayType = model.FoodDayType;
                    //found.FoodId = model.FoodId;
                    found.Unit = model.Unit;
                    found.Price = model.Price;
                    found.Quantity = model.Quantity;
                    //found.QuantityOrder = model.QuantityOrder;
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
                return Error(new { Message = ex.Message, Detail = ex });
            }
        }

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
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
                var found = db.FoodDays.Where(t => t.Code == code).FirstOrDefault();
                if (found != null)
                {
                    db.FoodDays.Remove(found);
                    await db.SaveChangesAsync();
                    return Success();
                }
                return Error("Not found!");
            }
            catch (Exception ex)
            {
                return Error(new { Message = ex.Message, Detail = ex });
            }
        }


        [HttpPost("copyItem")]
        public async Task<IActionResult> MakeCopy([FromBody] FoodDay model)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 6 || t.RoleId == 7);
                //var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                if (!(admin || adminDepart))
                {
                    return Error("Bạn không có quyền thực hiện!");
                }
                var found = await db.FoodDays.FirstOrDefaultAsync(t => t.Code == model.Code);
                if (found == null)
                    return Error(new
                    {
                        model = model,
                        Message = "Not found!"
                    });
                //string code = DateTime.Now.ToString("yyMMddHHmmssff");
                // Random random = new Random();
                // string randomChar = random.Next(0, 10).ToString(); // Tạo một số ngẫu nhiên từ 0 đến 9
                // string code = DateTime.Now.ToString("yyyMMddHHmmss") + randomChar; // 15 ký tự
                string code = Guid.NewGuid().ToString("N").Substring(0, 15); // 14 ký tự
                db.FoodDays.Add(
                    new FoodDay
                    {
                        Code = code,
                        FoodDate = model.FoodDate,
                        //
                        MealType = found.MealType,
                        FoodDayType = found.FoodDayType,
                        FoodId = found.FoodId,
                        Unit = found.Unit,
                        Price = found.Price,
                        Quantity = 30,//found.Quantity,
                        QuantityOrder = 0,
                        SupplierCode = found.SupplierCode
                    }
                );
                await db.SaveChangesAsync();
                return Ok(new
                {
                    Message = "Đã tạo bản sao thành công",
                    model = model,
                    found = found
                });
            }
            catch (Exception ex)
            {
                return Error(new { model = model, Message = ex.Message, Detail = ex });
            }
        }

        public IQueryable<FoodOrder> GetDataExcel(int page = 1, int pageSize = 50,
                                        string search = null, string code = null,
                                         string creator = null, DateTime? from = null, DateTime? to = null, StatusOrder? status = null)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

                if (!from.HasValue)
                {
                    from = (DateTime.Now).AddDays(-1);
                }
                if (!to.HasValue)
                {
                    to = DateTime.Now;
                }
                var query = db.FoodOrders.Where(t => (status == null || t.Status == status.Value) &&
                (from.Value.Date <= t.OrderDate.Date && t.OrderDate.Date <= to.Value.Date)).AsNoTracking();

                return query;
            }
            catch
            {
                return null;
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

                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "-Order.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report FHS");

                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:E2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A2:E2").Style.Border.BottomBorderColor = XLColor.Gray;
                        worksheet.Range("A3:E3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:E3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 3) + ":E" + (query.Count + 3)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 3) + ":E" + (query.Count + 3)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A3:A" + (query.Count + 3)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:A" + (query.Count + 3)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("E3:E" + (query.Count + 3)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("E3:E" + (query.Count + 3)).Style.Border.RightBorderColor = XLColor.Gray;

                        // //thin title
                        worksheet.Range("A3:E3").Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:E3").Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("B3:E3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("B3:E3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A4:E" + (query.Count + 3)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A4:E" + (query.Count + 3)).Style.Border.LeftBorderColor = XLColor.Gray;

                        //title
                        worksheet.Range("A1:E1").Merge();
                        worksheet.Range("B2:E2").Merge();
                        //worksheet.Range("C2:M2").Merge();
                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        // worksheet.Range("A3:A4").Merge();
                        // worksheet.Range("B3:C3").Merge();
                        // worksheet.Range("D3:D4").Merge();
                        // worksheet.Range("E3:F3").Merge();
                        // worksheet.Range("G3:G4").Merge();

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 20;
                        worksheet.Column(3).Width = 18;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 18;

                        worksheet.Row(3).Height = 50;

                        //center content
                        worksheet.Range("A3:D" + (query.Count + 3)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A3:D" + (query.Count + 3)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B3:B26").Style.Font.FontName = "台塑體";
                        worksheet.Range("B3:B26").Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "BÁO CÁO SUẤT ĂN";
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
                        b3.Value = "Ngày đặt\n訂購日期"; // "廠處別";
                        b3.Style.Font.FontName = "台塑體";
                        b3.Style.Font.FontSize = 12;
                        b3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        b3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var c3 = worksheet.Cells("C3");
                        c3.Value = "Mã đơn \n代碼訂單";
                        c3.Style.Font.FontName = "台塑體";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;
                        c3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c3.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var d3 = worksheet.Cells("D3");
                        d3.Value = "Nhân viên\n人員代號";
                        d3.Style.Font.FontName = "台塑體";
                        d3.Style.Font.FontSize = 12;
                        d3.Style.Alignment.WrapText = true;

                        var e3 = worksheet.Cells("E3");
                        e3.Value = "Thành tiền\n支付";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        e3.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        //

                        //Content
                        var startRow = 2;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].OrderDate.ToString("yyyy-MM-dd HH:mm");
                            worksheet.Cell(endRow, 3).Value = query[index - 1].Code;
                            worksheet.Cell(endRow, 4).Value = query[index - 1].UserName;
                            //worksheet.Cell(endRow, 3).Value = query[index - 1].FullName;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].Total;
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
