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
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using System.ComponentModel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using GsHoangAnh.Api.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class SyncController : BaseController
    {

        private readonly HttpClient _client = new HttpClient();
        private IServiceProvider _services;

        public SyncController(IServiceProvider services)
        {
            _services = services;
            // _actionUrls = new List<string> {
            //     "/background/CheckAndExecuteAutomation",
            //     "/background/CheckAndNotifyJob",
            //     "/background/CheckAndNotifyContract",
            // };

        }

        [HttpGet("managerSends")]
        public async Task<IActionResult> AsyncManagerSend(int total = 0)
        {
            try
            {
                string url = "https://www.fhs.com.tw/fhs_covid_api/sql?captcha=fHs0723";
                var json = JsonConvert.SerializeObject(new SyncItemUser
                {
                    Query = $"SELECT * FROM ManagerLogs WHERE (LogTime >= '2024-07-01' AND LogTime < '2024-08-01') ORDER BY Id DESC OFFSET {total * 200} ROWS FETCH NEXT 200 ROWS ONLY;"
                    //Query = $"SELECT u.UserName FROM Users AS u JOIN UserRoles AS ur ON u.Id = ur.UserId WHERE ur.RoleId = 11 ORDER BY u.UserName ASC OFFSET {total * 100} ROWS FETCH NEXT 100 ROWS ONLY;"
                    //$"SELECT UserName,FullName, Email, PhoneNumber, CompanyCode, DepartmentCode, JoinDate, Birthday, DepartmentName, Status, CASE WHEN sex = '男' THEN 1 ELSE 2 END AS Gender FROM Users WHERE status = 1 AND UserName LIKE 'VN%' ORDER BY UserName OFFSET {total * 300} ROWS FETCH NEXT 300 ROWS ONLY"
                });
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    var managers = JsonConvert.DeserializeObject<List<ManagerLog>>(responseBody);
                    var totalDb = managers.Count();
                    var totalSuccess = 0;
                    if (managers != null && managers.Any())
                    {
                        // await db.ManagerLogs.AddRangeAsync(managers.Select(t => new ManagerLog
                        // {
                        //     Status = t.Status,
                        //     Content = t.Content,
                        //     ObjectCode = t.ObjectCode,
                        //     UserName = t.UserName,
                        //     LogTime = t.LogTime
                        // }).ToList());
                        // await db.SaveChangesAsync();
                        // totalSuccess += 1;
                        foreach (var obj in managers)
                        {

                            var found = await db.ManagerSends.FirstOrDefaultAsync(t => t.Code == obj.ObjectCode);
                            if (found != null)
                            {
                                await db.ManagerLogs.AddAsync(new ManagerLog
                                {
                                    Status = obj.Status,
                                    Content = obj.Content,
                                    ObjectCode = obj.ObjectCode,
                                    UserName = obj.UserName,
                                    LogTime = obj.LogTime,
                                    //ManagerSend = found
                                });
                                await db.SaveChangesAsync();
                                totalSuccess += 1;
                            }
                        }
                    }
                    return Ok(new
                    {
                        Message = "Sync success!",
                        totalDb = totalDb,
                        totalSuccess = totalSuccess
                    });
                }
                else
                {
                    return Error(new
                    {
                        error = true,
                        Message = "API call failed.",
                        StatusCode = response.StatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Details = ex
                });
            }
        }

        [HttpGet("managers")]
        public async Task<IActionResult> AsyncManager(int total = 0)
        {
            try
            {
                string url = "https://www.fhs.com.tw/fhs_covid_api/sql?captcha=fHs0723";
                var json = JsonConvert.SerializeObject(new SyncItemUser
                {
                    Query = $"SELECT * FROM ManagerInternals WHERE (dateConfirmed >= '2024-07-01' AND dateConfirmed < '2024-08-01') OR (createDate >= '2024-07-01' AND createDate < '2024-08-01') ORDER BY dateConfirmed DESC OFFSET {total * 100} ROWS FETCH NEXT 100 ROWS ONLY;"
                    //Query = $"SELECT u.UserName FROM Users AS u JOIN UserRoles AS ur ON u.Id = ur.UserId WHERE ur.RoleId = 11 ORDER BY u.UserName ASC OFFSET {total * 100} ROWS FETCH NEXT 100 ROWS ONLY;"
                    //$"SELECT UserName,FullName, Email, PhoneNumber, CompanyCode, DepartmentCode, JoinDate, Birthday, DepartmentName, Status, CASE WHEN sex = '男' THEN 1 ELSE 2 END AS Gender FROM Users WHERE status = 1 AND UserName LIKE 'VN%' ORDER BY UserName OFFSET {total * 300} ROWS FETCH NEXT 300 ROWS ONLY"
                });
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    var managers = JsonConvert.DeserializeObject<List<ManagerInternal>>(responseBody);
                    var totalDb = managers.Count();
                    var totalSuccess = 0;
                    if (managers != null && managers.Any())
                    {
                        foreach (var obj in managers)
                        {
                            var found = await db.ManagerInternals.FirstOrDefaultAsync(t => t.Code == obj.Code);
                            //await db.ManagerInternals.AddRangeAsync(managers);
                            if (found == null)
                            {
                                await db.ManagerInternals.AddAsync(obj);
                                await db.SaveChangesAsync();
                                totalSuccess += 1;
                            }
                        }
                    }
                    return Ok(new
                    {
                        Message = "Sync success!",
                        totalDb = totalDb,
                        totalSuccess = totalSuccess
                    });
                }
                else
                {
                    return Error(new
                    {
                        error = true,
                        Message = "API call failed.",
                        StatusCode = response.StatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Details = ex
                });
            }
        }



        [HttpGet("userRoles")]
        public async Task<IActionResult> AsyncUserRoles(int total = 0)
        {
            try
            {
                string url = "https://www.fhs.com.tw/fhs_covid_api/sql?captcha=fHs0719";
                var json = JsonConvert.SerializeObject(new SyncItemUser
                {
                    Query = $"SELECT u.UserName FROM Users AS u JOIN UserRoles AS ur ON u.Id = ur.UserId WHERE ur.RoleId = 11 ORDER BY u.UserName ASC OFFSET {total * 100} ROWS FETCH NEXT 100 ROWS ONLY;"
                    //$"SELECT UserName,FullName, Email, PhoneNumber, CompanyCode, DepartmentCode, JoinDate, Birthday, DepartmentName, Status, CASE WHEN sex = '男' THEN 1 ELSE 2 END AS Gender FROM Users WHERE status = 1 AND UserName LIKE 'VN%' ORDER BY UserName OFFSET {total * 300} ROWS FETCH NEXT 300 ROWS ONLY"
                });
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    var users = JsonConvert.DeserializeObject<List<ApplicationUser>>(responseBody);
                    if (users != null && users.Any())
                    {
                        var role = db.Roles.FirstOrDefault(t => t.Id == 4);
                        foreach (var rs in users)
                        {

                            var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == rs.UserName);
                            if (user != null)
                            {
                                await userManager.AddToRoleAsync(user, role.Name);
                            }
                        }
                    }
                    return Success();
                }
                else
                {
                    return Error(new
                    {
                        error = true,
                        Message = "API call failed.",
                        StatusCode = response.StatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Details = ex
                });
            }
        }

        [HttpPost("users")]
        public async Task<IActionResult> AsyncUsers(int total = 0)
        {
            try
            {
                return null;
                string url = "https://www.fhs.com.tw/fhs_covid_api/sql?captcha=fHs0709";
                var json = JsonConvert.SerializeObject(new SyncItemUser
                {
                    Query = $"SELECT UserName,FullName, Email, PhoneNumber, CompanyCode, DepartmentCode, JoinDate, Birthday, DepartmentName, Status, CASE WHEN sex = '男' THEN 1 ELSE 2 END AS Gender FROM Users WHERE status = 1 AND UserName LIKE 'VN%' ORDER BY UserName OFFSET {total * 300} ROWS FETCH NEXT 300 ROWS ONLY"
                });
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    string responseBody = await response.Content.ReadAsStringAsync();
                    var users = JsonConvert.DeserializeObject<List<ApplicationUser>>(responseBody);
                    if (users != null && users.Any())
                    {
                        foreach (var rs in users)
                        {
                            var appUser = new ApplicationUser
                            {
                                UserName = rs.UserName,
                                Email = rs.Email,
                                Gender = rs.Gender,
                                Status = IdentityStatus.Active,
                                PhoneNumber = rs.PhoneNumber,
                                FullName = rs.FullName,
                                DepartmentCode = rs.DepartmentCode,
                                DepartmentName = rs.DepartmentName,
                                CompanyCode = rs.CompanyCode,
                                JoinDate = rs.JoinDate,
                                Birthday = rs.Birthday,
                                EmailConfirmed = true
                            };

                            var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == rs.UserName);
                            if (user == null)
                            {
                                var createResult = await userManager.CreateAsync(appUser, "123456");
                                if (!createResult.Succeeded)
                                {
                                    return Error(new
                                    {
                                        error = true,
                                        Message = "Failed to create user.",
                                        Details = createResult.Errors
                                    });
                                }
                            }
                            else
                            {
                                user.FullName = rs.FullName;
                                await db.SaveChangesAsync();
                            }
                        }
                    }
                    return Success();
                }
                else
                {
                    return Error(new
                    {
                        error = true,
                        Message = "API call failed.",
                        StatusCode = response.StatusCode
                    });
                }
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    error = true,
                    Message = ex.Message,
                    Details = ex
                });
            }
        }


        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SyncItem model)
        {
            try
            {
                if (!db.ManagerDepartments.Any())
                {
                    await db.ManagerDepartments.AddRangeAsync(model.Items);
                    await db.SaveChangesAsync();
                    return Success();
                }
                var list = db.ManagerDepartments.Select(l => l.Code).ToHashSet();

                // Lọc items để giữ lại những phần tử có mã code không có trong list
                var items = model.Items.Where(item => !list.Contains(item.Code)).ToList();
                if (!items.Any())
                    return Success();
                await db.ManagerDepartments.AddRangeAsync(items);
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

        [HttpGet("fileVehicle")]
        public async Task<IActionResult> ImportVehiclesFromExcelAsync()
        {
            string filePath = "D:\\vehicles-v01.xlsx";

            if (!System.IO.File.Exists(filePath))
                return NotFound("File not found: " + filePath);

            try
            {

                var vehicles = new List<MgVehicle>();

                using (SpreadsheetDocument doc = SpreadsheetDocument.Open(filePath, false))
                {
                    var sheet = doc.WorkbookPart.Workbook.Sheets.GetFirstChild<Sheet>();
                    var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id);
                    var rows = wsPart.Worksheet.GetFirstChild<SheetData>().Elements<Row>();

                    foreach (var row in rows)
                    {
                        var cell = row.Elements<Cell>().FirstOrDefault();
                        if (cell == null) continue;

                        string raw = GetCellValue(doc, cell)?.Trim();
                        if (string.IsNullOrWhiteSpace(raw)) continue;

                        var parts = raw.Split(" - ");
                        if (parts.Length < 5) continue;
                        if (!vehicles.Any(t => t.Code == parts[0].Trim()))
                        {
                            vehicles.Add(new MgVehicle
                            {
                                Code = parts[0].Trim(),
                                UserName = parts[1].Trim(),
                                OwnerName = parts[2].Trim(),
                                Phone = parts[3].Trim(),
                                VehicleType = parts[4].Trim()
                            });
                        }
                    }
                }

                db.MgVehicles.AddRange(vehicles);
                await db.SaveChangesAsync();
                return Ok(new { message = "Imported successfully", count = vehicles.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Lỗi xử lý file: " + ex.Message);
            }
        }

        [HttpGet("notifyEdu10")]
        public async Task<IActionResult> NotifyEdu10(string userName = "")
        {

            try
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyTest(userName);
                }
                return Success();
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Lỗi xử lý file: " + ex.Message);
            }
        }

        private string GetCellValue(SpreadsheetDocument doc, Cell cell)
        {
            var value = cell.InnerText;

            if (cell.DataType == null) return value;

            if (cell.DataType == CellValues.SharedString)
            {
                var sstPart = doc.WorkbookPart.GetPartsOfType<SharedStringTablePart>().FirstOrDefault();
                return sstPart?.SharedStringTable.ElementAt(int.Parse(value)).InnerText;
            }

            return value;
        }

        [HttpPost("notify")]
        public async Task<IActionResult> NotifyTest(
    [FromBody] NotifyRequest request)
        {
            try
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyTest(request.AllUserNames, request.Title, request.Content);
                    return Success();
                }
            }
            catch (Exception ex)
            {
                return Error(new { Message = ex.Message, Detail = ex });
            }
        }

        public class NotifyRequest
        {
            public List<string> AllUserNames { get; set; }
            public string Title { get; set; } = "FHS Test";
            public string Content { get; set; } = "Content test";
        }
    }
    public class SyncItem
    {
        public string Query { get; set; }
        public List<ManagerDepartment> Items { get; set; }
    }
    public class SyncItemUser
    {
        public string Query { get; set; }
    }
}