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
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using System.Text;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    [ApiController]
    public class ManagerSendsController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 50,
                string search = null, string code = null, string creator = null, string supervisor = null, string signerSenior = null,
                 ManagerStatus? status = null, bool sort = false, bool? dateOut = null, ParcelType? type = null, string departCode = null)
        {
            try
            {
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);
                var departCodeCurrent = CurrentUser.DepartmentCode.Substring(0, 1);
                var query = db.ManagerSends.Include(t => t.Logs)
                .Where(t => admin || t.Creator == userName
                || t.Supervisor == userName || t.SignerSenior == userName || t.Outsider == userName ||
                (adminDepart && (departCodeCurrent == t.DepartCostBearing.Substring(0, 1) || departCodeCurrent == t.DepartShipping.Substring(0, 1)))).AsNoTracking();

                var totalTemp = await query.CountAsync(t => t.Status == ManagerStatus.SaveTemp);
                var totalPending = await query.CountAsync(t => t.Status == ManagerStatus.Pending);
                var totalSuccess = await query.CountAsync(t => t.Status == ManagerStatus.Success);

                query = query.Where(t => (string.IsNullOrWhiteSpace(search) || t.Creator.Contains(search.ToUpper()) || t.Supervisor.Contains(search.ToUpper()) || t.SupervisorName.Contains(search)
                                 || t.CreatorName.Contains(search) || t.SignerSenior.Contains(search.ToUpper()) || t.SignerSeniorName.Contains(search)
                                || t.Code.Contains(search) || t.ParcelCode.Contains(search))
                                && (string.IsNullOrWhiteSpace(code) || t.Code == code)
                                && (status == null || t.Status == status)
                                && (type == null || t.ParcelType == type)
                                && (string.IsNullOrWhiteSpace(departCode) || t.DepartCostBearing == departCode || t.DepartShipping == departCode)).AsNoTracking();
                //#Total
                var total = await query.CountAsync();

                if (dateOut.HasValue)
                {
                    if (dateOut.Value)
                    {
                        query = query.OrderBy(t => t.DateSend).OrderBy(t => t.OutShippingDate);
                    }
                    else
                        query = query.OrderByDescending(t => t.DateSend).OrderByDescending(t => t.OutShippingDate);
                }
                else
                {
                    if (sort)
                    {
                        query = query.OrderBy(t => t.DateSend);
                    }
                    else
                        query = query.OrderByDescending(t => t.DateSend);
                }
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatManagerSend(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, creator, supervisor, signerSenior, status, sort, dateOut, type, departCode);
                }

                // //logs
                // var logs = new List<Log>();
                // try{
                //     if(query.Any()){
                //         await query.ForEachAsync(t=> {

                //         });
                //     }
                // }catch{}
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
        public async Task<IActionResult> Create([FromBody] ManagerSend model)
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

                if (db.ManagerSends.Any(t => t.ParcelCode == model.ParcelCode))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Xin hãy tải lại danh sách, Mã bưu kiện này bạn vừa mới thêm lúc nãy rồi!"
                    });
                }

                // if (string.IsNullOrWhiteSpace(model.Supervisor))
                // {
                //     return Error(new
                //     {
                //         error = true,
                //         Message = "VNW Chủ quản là bắt buộc nhập."
                //     });
                // }
                var currentDate = DateTime.Now;
                string code = string.Format("{0}-{1}", currentDate.ToString("yyyyMMdd").Substring(1, 7), currentDate.ToString("HHmmss"));

                if (db.ManagerSends.Any(t => t.Code == code))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "Trùng mã đơn, xin hãy chờ hệ thống xử lý 30s"
                    });
                }
                // if ((string.IsNullOrWhiteSpace(model.SignerSenior)) && string.IsNullOrWhiteSpace(model.Supervisor))
                // {
                //     return Error(new
                //     {
                //         error = true,
                //         Message = "Phải nhập vào ít nhất một VNW của chủ quản"
                //     });
                // }

                //#. check user
                string creator = null;
                string signer = null;
                string signerSenior = null;
                string outsiderName = null;
                try
                {
                    model.Creator = model.Creator.ToUpper().Trim();
                    var user1 = await userManager.FindByNameAsync(model.Creator);
                    if (user1 != null)
                    {
                        creator = user1.FullName.Length > 10 ? user1.FullName.Substring(user1.FullName.Length - 10, 10) : user1.FullName;
                    }
                    else
                    {
                        return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Creator));
                    }
                    if (!string.IsNullOrWhiteSpace(model.Supervisor))
                    {
                        model.Supervisor = model.Supervisor.ToUpper().Trim();
                        var user2 = await userManager.FindByNameAsync(model.Supervisor);
                        if (user2 != null)
                        {
                            signer = user2.FullName.Length > 10 ? user2.FullName.Substring(user2.FullName.Length - 10, 10) : user2.FullName;
                            // if (string.IsNullOrWhiteSpace(model.SignerSenior))
                            // {
                            //     model.SignerSenior = model.Supervisor;
                            // }
                        }
                        else
                        {
                            return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Supervisor));
                        }
                    }
                    // if (!string.IsNullOrWhiteSpace(model.SignerSenior))
                    // {
                    //     model.SignerSenior = model.SignerSenior.ToUpper().Trim();
                    //     var user3 = await userManager.FindByNameAsync(model.SignerSenior);
                    //     if (user3 != null)
                    //     {
                    //         signerSenior = user3.FullName.Length > 10 ? user3.FullName.Substring(user1.FullName.Length - 10, 10) : user3.FullName;
                    //     }
                    //     else
                    //     {
                    //         return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.SignerSenior));
                    //     }
                    // }

                    if (!string.IsNullOrWhiteSpace(model.Outsider))
                    {
                        model.Outsider = model.Outsider.ToUpper().Trim();
                        var user = await userManager.FindByNameAsync(model.Outsider);
                        if (user != null)
                        {
                            outsiderName = user.FullName.Length > 55 ? user.FullName.Substring(user.FullName.Length - 55, 55) : user.FullName;
                        }
                        else
                        {
                            return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Outsider));
                        }
                    }

                }
                catch { }


                TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)

                var obj = new ManagerSend
                {
                    Code = code,

                    Creator = model.Creator,
                    CreatorName = creator,
                    Supervisor = model.Supervisor,
                    SupervisorName = signer,
                    // SignerSenior = model.SignerSenior,
                    // SignerSeniorName = signerSenior,
                    //
                    DepartShipping = model.DepartShipping,
                    DepartCostBearing = model.DepartCostBearing,
                    ParcelCode = model.ParcelCode,
                    Recipient = model.Recipient,
                    RecipientPhone = model.RecipientPhone,
                    RecipientAddress = model.RecipientAddress,
                    ParcelType = model.ParcelType,
                    //
                    OutShippingDate = model.OutShippingDate.Date + ts,
                    ParcelWeight = model.ParcelWeight,
                    ParcelCost = model.ParcelCost,
                    Note = model.Note,
                    //
                    Outsider = model.Outsider,
                    OutsiderName = outsiderName,

                    DateSend = model.DateSend.Date + ts,
                    //DateUpdate = currentDate,

                    CreateDate = currentDate,
                    Status = model.Status
                };

                db.ManagerSends.Add(obj);
                await db.SaveChangesAsync();
                await UpdateLog(model.Status, obj.Code, string.Format("{0} {1}", CurrentUser.UserName, CurrentUser.FullName));
                //notify                    
                await Notify(model.Status, model);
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
        public async Task<IActionResult> Update(string code, [FromBody] ManagerSend model)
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
                if (string.IsNullOrWhiteSpace(model.Supervisor))
                {
                    return Error(new
                    {
                        error = true,
                        Message = "VNW Chủ quản là bắt buộc nhập."
                    });
                }

                var currentDate = DateTime.Now;

                var found = await db.ManagerSends.FirstOrDefaultAsync(t => t.Code == code);

                if (found != null)
                {
                    try
                    {
                        //if ((string.IsNullOrWhiteSpace(model.SignerSenior)) && string.IsNullOrWhiteSpace(model.Supervisor))
                        if (string.IsNullOrWhiteSpace(model.Supervisor))
                        {
                            return Error(new
                            {
                                error = true,
                                Message = "Phải nhập vào VNW của chủ quản"
                            });
                        }

                        if (found.Creator != model.Creator)
                        {
                            model.Creator = model.Creator.ToUpper().Trim();
                            var user1 = await userManager.FindByNameAsync(model.Creator);
                            if (user1 != null)
                            {
                                found.Creator = model.Creator;
                                found.CreatorName = user1.FullName;
                            }
                            else
                            {
                                return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Creator));
                            }
                        }
                        if (found.Supervisor != model.Supervisor)
                        {
                            if (!string.IsNullOrWhiteSpace(model.Supervisor))
                            {
                                model.Supervisor = model.Supervisor.ToUpper().Trim();
                                var user2 = await userManager.FindByNameAsync(model.Supervisor);
                                if (user2 != null)
                                {
                                    found.Supervisor = model.Supervisor;
                                    found.SupervisorName = user2.FullName;
                                    // if (string.IsNullOrWhiteSpace(model.SignerSenior))
                                    // {
                                    //     model.SignerSenior = model.Supervisor;
                                    // }
                                }
                                else
                                {
                                    return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Supervisor));
                                }
                            }
                        }
                        // if (found.SignerSenior != model.SignerSenior)
                        // {
                        //     if (!string.IsNullOrWhiteSpace(model.SignerSenior))
                        //     {
                        //         model.SignerSenior = model.SignerSenior.ToUpper().Trim();
                        //         var user3 = await userManager.FindByNameAsync(model.SignerSenior);
                        //         if (user3 != null)
                        //         {
                        //             found.SignerSenior = model.SignerSenior;
                        //             found.SignerSeniorName = user3.FullName;
                        //         }
                        //         else
                        //         {
                        //             return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.SignerSenior));
                        //         }
                        //     }
                        // }
                        if (found.Outsider != model.Outsider)
                        {
                            model.Outsider = model.Outsider.ToUpper().Trim();
                            var user = await userManager.FindByNameAsync(model.Outsider);
                            if (user != null)
                            {
                                found.Outsider = model.Outsider;
                                found.OutsiderName = user.FullName.Length > 55 ? user.FullName.Substring(user.FullName.Length - 55, 55) : user.FullName;
                            }
                            else
                            {
                                return Error(string.Format("Không tìm thấy {0} trong hệ thống", model.Outsider));
                            }
                        }
                    }
                    catch { }

                    if (found.DateSend.Date != model.DateSend.Date)
                    {
                        TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)
                        found.DateSend = model.DateSend + ts;
                    }

                    //#2save
                    found.DepartShipping = model.DepartShipping;
                    found.DepartCostBearing = model.DepartCostBearing;
                    found.ParcelCode = model.ParcelCode;
                    found.Recipient = model.Recipient;
                    found.RecipientPhone = model.RecipientPhone;
                    found.RecipientAddress = model.RecipientAddress;
                    found.ParcelType = model.ParcelType;
                    //
                    if (found.OutShippingDate.Date != model.OutShippingDate.Date)
                    {
                        TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)
                        found.OutShippingDate = model.OutShippingDate.Date + ts;
                    }
                    found.ParcelWeight = model.ParcelWeight;
                    found.ParcelCost = model.ParcelCost;
                    found.Note = model.Note;
                    //

                    found.Status = model.Status;

                    await db.SaveChangesAsync();
                    await UpdateLog(model.Status, found.Code, string.Format("{0} {1}", CurrentUser.UserName, CurrentUser.FullName));
                    //notify                    
                    await Notify(model.Status, found);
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
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);

                var found = await db.ManagerSends.FirstOrDefaultAsync(t => t.Code == code);


                if (found != null)
                {
                    var isAllow = admin || (found.Creator == CurrentUser.UserName && found.CreateDate >= DateTime.Now.AddDays(-7));
                    if (!isAllow)
                    {
                        return Error("Không có quyền hoặc Đã vượt quá thời gian cho phép xóa (7days)");
                    }
                    try
                    {
                        var logs = db.ManagerLogs.Where(t => t.ObjectCode == code).ToList();
                        db.ManagerLogs.RemoveRange(logs);
                    }
                    catch { }
                    db.ManagerSends.Remove(found);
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
        public async Task<IActionResult> UpdateStatus([FromBody] ManagerSend model)
        {
            try
            {
                var found = await db.ManagerSends.FirstOrDefaultAsync(t => t.Code == model.Code);

                if (found != null)
                {
                    if (!string.IsNullOrWhiteSpace(found.Supervisor)) //|| !string.IsNullOrWhiteSpace(found.SignerSenior)
                    {
                        if (model.Status == ManagerStatus.WaitSign)
                            model.Status = ManagerStatus.WaitingReceipt;
                        // if (model.Status == ManagerStatus.WaitSign)
                        //     model.Status = ManagerStatus.WaitSignSenior;
                        if (model.Status == ManagerStatus.Success)
                            model.Status = ManagerStatus.Finished;
                    }
                    // //chi co cqc2
                    // if (string.IsNullOrWhiteSpace(found.SignerSenior) && (!string.IsNullOrWhiteSpace(found.Supervisor)))
                    // {
                    //     if (model.Status == ManagerStatus.WaitSign)
                    //         model.Status = ManagerStatus.WaitSignSenior;
                    //     if (model.Status == ManagerStatus.Success)
                    //         model.Status = ManagerStatus.Finished;
                    // }

                    found.Status = model.Status;
                    //found.DateUpdate = DateTime.Now;

                    await db.SaveChangesAsync();
                    await UpdateLog(model.Status, found.Code, string.Format("{0} {1}", CurrentUser.UserName, CurrentUser.FullName));
                    //notify                    
                    await Notify(model.Status, found);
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
        public async Task<IActionResult> UpdateOuts([FromBody] ManagerSend model)
        {
            try
            {
                var found = await db.ManagerSends.FirstOrDefaultAsync(t => t.Code == model.Code.Trim());

                if (found != null)
                {
                    if (found.OutShippingDate.Date != model.OutShippingDate.Date)
                    {
                        var currentDate = DateTime.Now;
                        TimeSpan ts = new TimeSpan(currentDate.Hour, currentDate.Minute, currentDate.Second); //giờ phút lấy từ server (tại thời điểm tạo)
                        found.OutShippingDate = model.OutShippingDate.Date + ts;
                    }
                    found.ParcelWeight = model.ParcelWeight;
                    found.ParcelCost = model.ParcelCost;
                    found.Status = model.Status;
                    //found.DateUpdate = DateTime.Now;

                    await db.SaveChangesAsync();

                    // fire-and-forget: chạy song song, client đã nhận phản hồi
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await UpdateLog(model.Status, found.Code,
                                $"{CurrentUser.UserName} {CurrentUser.FullName}");

                            var notifyUser = db.Users.FirstOrDefault(t => t.UserName == found.Creator);
                            if (notifyUser != null)
                            {
                                await SendNotificationAsync(
                                    "FHS Express",
                                    $"{found.Outsider} {found.OutsiderName} đã cập nhật đơn code:{found.Code}",
                                    $"send/{found.Code}",
                                    new[] { notifyUser.Id });

                                string to = notifyUser.UserName + "@vnfpg";
                                string content =
                                    $"<b>{CurrentUser.UserName} {CurrentUser.FullName} đã cập nhật đơn code:{found.Code}</b><br/>" +
                                    $"- Step 1: Open FHS VN <br/>- Step 2: search code <code>{found.Code}</code>";
                                await SendNoteAsync(to, "FHS Express", content);
                            }
                        }
                        catch { /* log nếu cần */ }
                    });

                    // trả về ngay cho client
                    return Success();
                    // await UpdateLog(model.Status, found.Code, string.Format("{0} {1}", CurrentUser.UserName, CurrentUser.FullName));
                    // //notify                    
                    // try
                    // {
                    //     var notifyUser = db.Users.FirstOrDefault(t => t.UserName == found.Creator);
                    //     if (notifyUser != null)
                    //         await SendNotificationAsync("FHS Express",
                    //         string.Format("{0} {1} đã cập nhật đơn code:{2}", found.Outsider, found.OutsiderName, found.Code),
                    //         string.Format("send/{0}", found.Code),
                    //         new[] { notifyUser.Id });

                    //     // await firebaseService.PushNotificationAsync(new[] { notifyUser.Id }, new
                    //     // {
                    //     //     Action = "Update",
                    //     //     Message = string.Format("{0} đã cập nhật đơn", found.Outsider)
                    //     // });

                    //     // //send note
                    //     string to = notifyUser.UserName + "@vnfpg";
                    //     string content = string.Format("<b>{0} {1} đã cập nhật đơn code:{2}</b><br/>- Step 1: Open FHS VN <br/>- Step 2: search code <code>{2}</code>", CurrentUser.UserName, CurrentUser.FullName, found.Code);
                    //     await SendNoteAsync(to, "FHS Express", content);
                    // }
                    // catch { }
                    // return Success();
                }
                else
                {
                    return Error("Không tìm thấy đơn cho mã code: " + model.Code);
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

        [HttpGet("notify")]
        public async Task<IActionResult> TestNotify(string title = "FHS Notify", string content = "", int id = 3)
        {

            // await firebaseService.PushNotificationV1Async(new[] { 7, 8 }, new HttpV1Body
            // {
            //     Title = "FHS Express",
            //     Body = "VNW0012345 đã cập nhật đơn"
            // });

            // Thông báo thử nghiệm
            await SendNotificationAsync(title, content, "fhs/test", new[] { id });
            return Success();
        }

        [HttpGet("note")]
        public async Task<IActionResult> TestNote(string title = "FHS Notify", string content = "test send note", string username = "VNW0014502")
        {
            // //send note
            string to = username + "@vnfpg";
            await SendNoteAsync(to, "FHS Express", content);
            return Success();

            try
            {
                var formBody = new Dictionary<string, string> {
                                   { "receiverTo", "VNW0014502@vnfpg" },
                                   { "mailSubject", "Test send note" },
                                   { "systemName", "FHS-System自動" },
                                   { "mailContent", "This is content"},
                                   { "receiverCc", ""},
                                   { "systemOwner", ""},
                                   { "notesModel", ""} };

                using (var httpClient = new HttpClient())
                {
                    // var contentType = new MediaTypeWithQualityHeaderValue("application/json");
                    // var baseAddress = "http://10.199.15.92:8920";
                    // var api = "/NotesSend";
                    // httpClient.BaseAddress = new Uri(baseAddress);
                    // httpClient.DefaultRequestHeaders.Accept.Add(contentType);

                    // var jsonData = JsonConvert.SerializeObject(formBody);
                    // var contentData = new StringContent(jsonData, Encoding.UTF8, "application/json");

                    // var response = await httpClient.PostAsync(api, contentData);

                    // if (response.IsSuccessStatusCode)
                    // {
                    //     var stringData = await response.Content.ReadAsStringAsync();
                    //     var result = JsonConvert.DeserializeObject<object>(stringData);
                    //     return Ok(new {
                    //         result = result
                    //     });
                    // }                    
                }
                return Error("Not found");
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
                var userName = CurrentUser.UserName;
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 3);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 4);

                var query = db.ManagerSends.Where(t => t.Code == code).AsNoTracking();
                if (!(admin || adminDepart || query.Any(t => t.Creator == userName || t.Supervisor == userName)))
                {
                    return Error("not allow");
                }
                if (query.Any())
                {
                    return Ok((await FormatManagerSend(query).ToListAsync()).FirstOrDefault());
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

        public async Task Notify(ManagerStatus status, ManagerSend found)
        {
            try
            {
                //var users = new[3] { 1 };
                var notifyUsers = db.Users.Where(t =>
                 ((found.Status == ManagerStatus.OutsourcedPerImport
                 || found.Status == ManagerStatus.OutsourcedPerReturn
                 || found.Status == ManagerStatus.Return
                 || found.Status == ManagerStatus.OutsourcedPerReturn) && t.UserName.ToUpper().Trim() == found.Creator.ToUpper().Trim())

                 || ((found.Status == ManagerStatus.WaitSign || found.Status == ManagerStatus.Pending) && (t.UserName.ToUpper().Trim() == found.Supervisor.ToUpper())) //|| t.UserName.ToUpper() == found.SignerSenior.ToUpper().Trim()

                  || ((found.Status == ManagerStatus.WaitingReceipt ||
                  found.Status == ManagerStatus.PersonnelReturn) && t.UserName.ToUpper().Trim() == found.Outsider.ToUpper().Trim()));

                if (notifyUsers.Any())
                {
                    await SendNotificationAsync("FHS Express",
                            string.Format("{0} {1}已更新本單編號：{2}", CurrentUser.UserName, CurrentUser.FullName, found.ParcelCode),
                            string.Format("send/{0}", found.Code),
                            notifyUsers.Select(t => t.Id).Distinct().ToArray());
                    // //send note
                    string to = string.Join(",", notifyUsers.Select(t => t.UserName + "@vnfpg"));
                    string content = string.Format("<b>{0} {1}已更新本單編號：{2}</b><br/>第一方式：請啟動應用FHSVN查詢該單詳細資訊並核簽。<br/>第二方式：請點下列連結進入電子表單系統查詢該單詳細資訊並核簽。<code>{2}</code>", CurrentUser.UserName, CurrentUser.FullName, found.ParcelCode);
                    content = content + "<br/><a href='https://www.fhs.com.tw/fhs_vn/manager-send' target='_blank'>https://www.fhs.com.tw/fhs_vn/manager-send</a><br/>謝謝。";
                    await SendNoteAsync(to, "FHS Express", content);
                }

            }
            catch
            {

            }
        }

        public async Task UpdateLog(ManagerStatus status, string code, string creator)
        {
            int stt = 0;
            string content = "";
            switch (status)
            {
                case ManagerStatus.SaveTemp:
                    stt = 0;
                    content = string.Format("{0}開單（呈核）", creator);
                    break;
                case ManagerStatus.WaitSign:
                    stt = 1;
                    if (db.ManagerLogs.Any(t => t.ObjectCode == code && t.Status == 1))
                        content = string.Format("{0}更新單", creator);
                    else
                        content = string.Format("{0}開單（呈核）", creator);

                    break;
                case ManagerStatus.WaitSignSenior:
                    stt = 13;
                    content = string.Format("{0} CQ trực tiếp đã ký (直屬主管核准)", creator);
                    break;

                case ManagerStatus.WaitingReceipt:
                    stt = 2;
                    //await AddLogAsync(2, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} đã ký (核准)", creator));
                    content = string.Format("{0}二級主管核准（核准）", creator);
                    break;
                case ManagerStatus.OutsourcedPerImport:
                    stt = 3;
                    //await AddLogAsync(3, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} của Thầu xác nhận (確認收件)", creator));
                    content = string.Format("{0}廠商人員確認收件（確認）", creator);
                    break;

                case ManagerStatus.Censorship:
                    stt = 4;
                    //await AddLogAsync(4, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} của Thầu nhập thông tin (轉送)", creator));
                    content = string.Format("{0}廠商人員輸入郵件費用（轉送）", creator);
                    break;
                case ManagerStatus.Pending:
                    stt = 5;
                    //await AddLogAsync(5, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} của Bộ phận xác nhận (呈核)", creator));
                    content = string.Format("{0}開單人確認郵件費用（呈核）", creator);
                    break;
                case ManagerStatus.Success:
                    stt = 6;
                    //await AddLogAsync(6, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} đã duyệt kết thúc (核准)", creator));
                    content = string.Format("{0} CQTT đã ký (直屬主管核准)", creator);
                    break;
                case ManagerStatus.Finished:
                    stt = 14;
                    //await AddLogAsync(6, code, LogObject.ManagerSend, LogType.Update, string.Format("{0} đã duyệt kết thúc (核准)", creator));
                    content = string.Format("{0}二級主管審核核准（核准）", creator);
                    break;

                case ManagerStatus.Return:
                case ManagerStatus.SupervisorReturn:
                //case ManagerStatus.SignerSeniorReturn:
                case ManagerStatus.PersonnelCacel:
                case ManagerStatus.OutsourcedPerReturn:
                default:
                    stt = 7;
                    content = string.Format("{0}退回", creator);
                    break;
            }
            try
            {
                await db.ManagerLogs.AddAsync(new ManagerLog
                {
                    LogTime = DateTime.Now,
                    Status = stt,
                    Content = content,
                    ObjectCode = code,
                    UserName = CurrentUser.UserName
                });

                await db.SaveChangesAsync();
            }
            catch { }

        }

        public IQueryable<ManagerSend> GetDataExcel(int page = 1, int pageSize = 50,
                        string search = null, string code = null, string creator = null, DateTime? from = null, DateTime? to = null,
                        ManagerStatus status = ManagerStatus.Success)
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
                var query = db.ManagerSends.Where(t => t.Status == status
                && from.Value.Date <= t.DateSend.Date && t.DateSend.Date <= to.Value.Date).AsNoTracking();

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
                        ManagerStatus status = ManagerStatus.Success)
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
                var list = await FormatManagerSend(query).ToListAsync();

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
                ManagerStatus status = ManagerStatus.Success)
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
                string fileName = DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " Report Express.xlsx";
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        IXLWorksheet worksheet =
                        workbook.Worksheets.Add("Report department FHS");


                        // worksheet.Range("A2:T2").Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Range("A2:M2").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A2:M2").Style.Border.BottomBorderColor = XLColor.Gray;
                        worksheet.Range("A4:M4").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A4:M4").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A" + (query.Count + 4) + ":M" + (query.Count + 4)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A" + (query.Count + 4) + ":M" + (query.Count + 4)).Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:A" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("M3:M" + (query.Count + 4)).Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("M3:M" + (query.Count + 4)).Style.Border.RightBorderColor = XLColor.Gray;

                        //thin title
                        worksheet.Range("A3:M4").Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A3:M4").Style.Border.LeftBorderColor = XLColor.Gray;

                        worksheet.Range("C3:H3").Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("C3:H3").Style.Border.BottomBorderColor = XLColor.Gray;

                        worksheet.Range("A5:M" + (query.Count + 4)).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        worksheet.Range("A5:M" + (query.Count + 4)).Style.Border.LeftBorderColor = XLColor.Gray;

                        //title
                        worksheet.Range("A1:M1").Merge();
                        worksheet.Range("B2:M2").Merge();
                        //worksheet.Range("C2:M2").Merge();
                        //Hợp nhất các ô + căn giữa dọc (trên xuống)                    
                        worksheet.Range("A3:A4").Merge(); worksheet.Range("A3:A4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("B3:B4").Merge(); worksheet.Range("B3:B4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("C3:D3").Merge(); worksheet.Range("C3:D3").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("E3:F3").Merge(); worksheet.Range("E3:F3").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("G3:H3").Merge(); worksheet.Range("G3:H3").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("I3:I4").Merge(); worksheet.Range("I3:I4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("J3:J4").Merge(); worksheet.Range("J3:J4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("K3:K4").Merge(); worksheet.Range("K3:K4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("L3:L4").Merge(); worksheet.Range("L3:L4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("M3:M4").Merge(); worksheet.Range("M3:M4").Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        //căn giữa ngang 
                        worksheet.Column(1).Width = 5;
                        worksheet.Column(2).Width = 18;
                        worksheet.Column(3).Width = 10;
                        worksheet.Column(4).Width = 23;
                        worksheet.Column(5).Width = 10;
                        worksheet.Column(6).Width = 23;
                        worksheet.Column(7).Width = 17;
                        worksheet.Column(8).Width = 17;
                        worksheet.Column(9).Width = 25;
                        worksheet.Column(10).Width = 15;
                        worksheet.Column(11).Width = 15;
                        worksheet.Column(12).Width = 15;
                        worksheet.Column(13).Width = 15;

                        worksheet.Row(3).Height = 50;

                        worksheet.Range("A1:A26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("B3:B26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("C3:C26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("E3:E26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("G3:G26").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        worksheet.Range("I3:M4").Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //center content
                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        worksheet.Range("A5:I" + (query.Count + 4)).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

                        //font + size chữ theo cột B
                        worksheet.Range("B3:B26").Style.Font.FontName = "台塑體";
                        worksheet.Range("B3:B26").Style.Font.FontSize = 12;

                        //worksheet.Cell(1, 5).Value = "河静廠區員工/廠商出勤與體溫量測結果彙總表";
                        var r1 = worksheet.Cells("A1");
                        r1.Value = "每月快遞寄件下載畫面";
                        r1.Style.Font.FontName = "台塑體";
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
                        c3.Value = "Bộ Phận \n寄件部門";
                        c3.Style.Font.FontName = "台塑體";
                        c3.Style.Font.FontSize = 12;
                        c3.Style.Alignment.WrapText = true;

                        //
                        var c4 = worksheet.Cells("C4");
                        c4.Value = "Mã BP \n代碼部門";
                        c4.Style.Font.FontName = "台塑體";
                        c4.Style.Font.FontSize = 12;
                        c4.Style.Alignment.WrapText = true;
                        c4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        c4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var d4 = worksheet.Cells("D4");
                        d4.Value = "Tên BP \n名稱部門";
                        d4.Style.Font.FontName = "台塑體";
                        d4.Style.Font.FontSize = 12;
                        d4.Style.Alignment.WrapText = true;
                        d4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        d4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var e3 = worksheet.Cells("E3");
                        e3.Value = "BP Chịu chi phí \n成本負擔部門代號";
                        e3.Style.Font.FontName = "台塑體";
                        e3.Style.Font.FontSize = 12;
                        e3.Style.Alignment.WrapText = true;
                        var e4 = worksheet.Cells("E4");
                        e4.Value = "Mã BP \n代碼部門";
                        e4.Style.Font.FontName = "台塑體";
                        e4.Style.Font.FontSize = 12;
                        e4.Style.Alignment.WrapText = true;
                        e4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        e4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
                        var f4 = worksheet.Cells("F4");
                        f4.Value = "Tên BP \n名稱部門";
                        f4.Style.Font.FontName = "台塑體";
                        f4.Style.Font.FontSize = 12;
                        f4.Style.Alignment.WrapText = true;
                        f4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        f4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var g3 = worksheet.Cells("G3");
                        g3.Value = "Nhân viên \n人員";
                        g3.Style.Font.FontName = "台塑體";
                        g3.Style.Font.FontSize = 12;
                        g3.Style.Alignment.WrapText = true;
                        //
                        var g4 = worksheet.Cells("G4");
                        g4.Value = "Mã nhân viên \n人員代號";
                        g4.Style.Font.FontName = "台塑體";
                        g4.Style.Font.FontSize = 12;
                        g4.Style.Alignment.WrapText = true;
                        var h4 = worksheet.Cells("H4");
                        h4.Value = "Họ tên \n人員代號";
                        h4.Style.Font.FontName = "台塑體";
                        h4.Style.Font.FontSize = 12;
                        h4.Style.Alignment.WrapText = true;
                        h4.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        h4.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        var i3 = worksheet.Cells("I3");
                        i3.Value = "Mã số bưu kiện \n郵件編號";
                        i3.Style.Font.FontName = "台塑體";
                        i3.Style.Font.FontSize = 12;
                        i3.Style.Alignment.WrapText = true;

                        var j3 = worksheet.Cells("J3");
                        j3.Value = "Địa điểm nhận bưu kiện \n收件地點";
                        j3.Style.Font.FontName = "台塑體";
                        j3.Style.Font.FontSize = 12;
                        j3.Style.Alignment.WrapText = true;

                        var k3 = worksheet.Cells("K3");
                        k3.Value = "Trọng lượng \n重量";
                        k3.Style.Font.FontName = "台塑體";
                        k3.Style.Font.FontSize = 12;
                        k3.Style.Alignment.WrapText = true;

                        var l3 = worksheet.Cells("L3");
                        l3.Value = "Chi phí \n費用";
                        l3.Style.Font.FontName = "台塑體";
                        l3.Style.Font.FontSize = 12;
                        l3.Style.Alignment.WrapText = true;

                        var m3 = worksheet.Cells("M3");
                        m3.Value = "Ghi chú \n備註";
                        m3.Style.Font.FontName = "台塑體";
                        m3.Style.Font.FontSize = 12;
                        m3.Style.Alignment.WrapText = true;

                        //Content
                        var startRow = 3;
                        var endRow = 1;
                        for (int index = 1; index <= query.Count; index++)
                        {
                            string departShipping = query[index - 1].DepartShipping;
                            string departCostBearing = query[index - 1].DepartCostBearing;
                            try
                            {
                                if (departs.Any(t => t.Code == departShipping))
                                {
                                    departShipping = departs.FirstOrDefault(t => t.Code == departShipping).NameTw;
                                }
                                if (departs.Any(t => t.Code == departCostBearing))
                                {
                                    departCostBearing = departs.FirstOrDefault(t => t.Code == departCostBearing).NameTw;
                                }
                            }
                            catch { }
                            endRow = index + 1 + startRow;
                            worksheet.Cell(endRow, 1).Value = index;
                            worksheet.Cell(endRow, 2).Value = query[index - 1].DateSend.ToString("yyyy-MM-dd");
                            worksheet.Cell(endRow, 3).Value = query[index - 1].DepartShipping;
                            worksheet.Cell(endRow, 4).Value = departShipping;
                            worksheet.Cell(endRow, 5).Value = query[index - 1].DepartCostBearing;
                            worksheet.Cell(endRow, 6).Value = departCostBearing;
                            worksheet.Cell(endRow, 7).Value = query[index - 1].Creator;
                            worksheet.Cell(endRow, 8).Value = query[index - 1].CreatorName;
                            worksheet.Cell(endRow, 9).Value = query[index - 1].ParcelCode;
                            worksheet.Cell(endRow, 10).Value = query[index - 1].RecipientAddress;
                            worksheet.Cell(endRow, 11).Value = query[index - 1].ParcelWeight;
                            worksheet.Cell(endRow, 12).Value = query[index - 1].ParcelCost;
                            worksheet.Cell(endRow, 13).Value = query[index - 1].Note;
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

                        //sum
                        var ss = worksheet.Cells("J" + endRow);
                        ss.Value = "SUM：";
                        //ss.Style.Font.FontName = "台塑體";
                        ss.Style.Font.FontSize = 12;
                        ss.Style.Font.FontColor = XLColor.Red;
                        ss.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
                        ss.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

                        worksheet.Cell(endRow, 11).Value = query.Sum(t => t.ParcelWeight);
                        worksheet.Cell(endRow, 12).Value = query.Sum(t => t.ParcelCost);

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