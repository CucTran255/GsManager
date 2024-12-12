using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.IO;
using System.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    //[ApiController]
    public class IncidentRpChecksController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "",
        string code = "", IncidentStatus? status = null, DateTime? dateOccurrence = null, string departCode = null)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 9); //「VNW0013453, VNW0005374 魏文疊、VNW0013635 白宗叡、VNW0004266 陳志強」

                var query = db.IncidentRpChecks.Where(t => (admin || t.Status != IncidentStatus.Save)
                && (admin || adminDepart || t.Creator == CurrentUserName || t.Checker == CurrentUserName || t.ContactPerson == CurrentUserName
                || t.Handler == CurrentUserName  || t.Processor == CurrentUserName)
                && (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                || t.Creator.Contains(search) || t.CreatorName.Contains(search)
                || t.Handler.Contains(search) || t.HandlerName.Contains(search)
                || t.Processor.Contains(search) || t.ProcessorName.Contains(search)
                || t.ContactPerson.Contains(search) || t.ContactPersonName.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                if (status.HasValue)
                {
                    query = query.Where(t => t.Status == status.Value);
                }
                if (!string.IsNullOrWhiteSpace(departCode))
                {
                    query = query.Where(t => t.DepartCode == departCode);
                }
                if (dateOccurrence.HasValue)
                {
                    query = query.Where(t => t.DateOfOccurrence.Date == dateOccurrence.Value.Date);
                }

                query = query.OrderByDescending(t => t.DateOfOccurrence);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatIncidentRpCheck(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, code, status, dateOccurrence, departCode);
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
                var query = db.IncidentRpChecks.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatIncidentRpCheck(query).ToListAsync()).FirstOrDefault());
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

        public async Task<string> GetFullName(string userName)
        {
            var found = await db.Users.FirstOrDefaultAsync(t => t.UserName == userName);
            return found?.FullName;
        }


        [HttpPost("createAuto")]
        public async Task<IActionResult> CreateAuto([FromBody] IncidentRpCheckBody model)
        {
            try
            {
                string myCode = "";
                bool isUpdate = true;

                //#1.Nếu người dùng nhấn nút gửi (cho chủ quản trực tiếp phê duyệt) thì kiểm tra đầy đủ các trường quan trọng
                if (model.Status == IncidentStatus.Pending)
                {
                    if (string.IsNullOrWhiteSpace(model.Subject))
                        return Error("Chưa nhập tiêu đề\n還沒有輸入主旨。");
                    if (string.IsNullOrWhiteSpace(model.IssueDes))
                        return Error("Chưa nhập mô tả vấn đề\n還沒有輸入問題說明。");

                    if (string.IsNullOrWhiteSpace(model.Creator))
                        return Error("Chưa nhập vào VNW người tạo đơn\n還沒有輸入填單人的VNW。");
                    model.CreatorName = await GetFullName(model.Creator);
                    if (string.IsNullOrWhiteSpace(model.CreatorName))
                        return Error(string.Format("{0} không có trong hệ thống.\n不在系统中。", model.Creator));

                    if (string.IsNullOrWhiteSpace(model.Checker))
                        return Error("Chưa chọn VNW Chủ quản\n尚未選擇VNW主管。");
                    model.CheckerName = await GetFullName(model.Checker);
                    if (string.IsNullOrWhiteSpace(model.CheckerName))
                        return Error(string.Format("{0} không có trong hệ thống.\n不在系统中。", model.Checker));

                    if (string.IsNullOrWhiteSpace(model.ContactPerson))
                    {

                    }
                    else
                    {
                        model.ContactPersonName = await GetFullName(model.ContactPerson);
                        if (string.IsNullOrWhiteSpace(model.ContactPersonName))
                            return Error(string.Format("{0} không có trong hệ thống.\n不在系统中。", model.ContactPerson));
                    }
                }

                var dateOfForm = new DateTime(
                                            model.DateOfForm.Year,
                                            model.DateOfForm.Month,
                                            model.DateOfForm.Day,
                                            Int32.Parse(model.TimeOfForm.Split(":").First()),
                                            Int32.Parse(model.TimeOfForm.Split(":").Last()),
                                            1);
                var dateOfOccurrence = new DateTime(
                                            model.DateOfOccurrence.Year,
                                            model.DateOfOccurrence.Month,
                                            model.DateOfOccurrence.Day,
                                            Int32.Parse(model.TimeOfOccurrence.Split(":").First()),
                                            Int32.Parse(model.TimeOfOccurrence.Split(":").Last()),
                                            1);
                //Kiểm tra nếu có thì cập nhật, ngược lại tự động thêm mới
                var found = await db.IncidentRpChecks.FirstOrDefaultAsync(t => t.Code == model.Code || (t.Creator == CurrentUserName && t.Status == IncidentStatus.Save));
                if (found != null)
                {
                    myCode = found.Code;
                    //
                    found.Subject = model.Subject;//factory
                    found.Creator = model.Creator;//station
                    found.CreatorName = model.CreatorName;
                    found.DepartCode = model.DepartCode;
                    found.DepartName = model.DepartName;
                    found.Extension = model.Extension;
                    //
                    found.IssueCate = model.IssueCate;
                    found.IssueDes = model.IssueDes;
                    found.SourceOfIssue = model.SourceOfIssue;
                    found.UrgencyLevel = model.UrgencyLevel;
                    //
                    found.DateOfForm = dateOfForm;
                    found.DateOfOccurrence = dateOfOccurrence;
                    //
                    found.ContactPerson = model.ContactPerson;
                    found.ContactPersonName = model.ContactPersonName;
                    found.Checker = model.Checker;
                    found.CheckerName = model.CheckerName;

                    //tránh trường hợp mở form ban đầu mà ko thể gán status (ko gán nên status bị = 0)
                    if (model.Status == IncidentStatus.Save || model.Status == IncidentStatus.Pending || model.Status == IncidentStatus.Signer)
                        found.Status = model.Status;

                    await db.SaveChangesAsync();
                }
                else
                {
                    string code = string.Format("{0}{1}", CurrentUser.DepartmentCode.Substring(0, 2), DateTime.Now.ToString("yyyMMddHHmmssff")); //BP-2024-09-17-1404-40-66
                    myCode = code;
                    isUpdate = false;
                    if(string.IsNullOrWhiteSpace(model.Creator)){
                        model.Creator = CurrentUser.UserName;
                        model.CreatorName = CurrentUser.FullName;
                    }
                    if(string.IsNullOrWhiteSpace(model.DepartCode)){
                        model.DepartCode = CurrentUser.DepartmentCode;
                        model.DepartName = CurrentUser.DepartmentName;
                    }

                    var myIncidentRpCheck = new IncidentRpCheck
                    {
                        Code = code,
                        Creator = model.Creator,
                        CreatorName = model.CreatorName,
                        ContactPerson = model.ContactPerson,
                        ContactPersonName = model.ContactPersonName,
                        DepartCode = model.DepartCode,
                        DepartName = model.DepartName,
                        Extension = model.Extension,
                        //
                        Checker = model.Checker,
                        CheckerName = model.CheckerName,
                        Subject = model.Subject,
                        DateOfForm = dateOfForm,
                        DateOfOccurrence = dateOfOccurrence,
                        CreateDate = DateTime.Now,
                        Status = IncidentStatus.Save
                    };

                    db.IncidentRpChecks.Add(myIncidentRpCheck);
                    await db.SaveChangesAsync();
                }
                //
                var query = db.IncidentRpChecks.Where(t => t.Code == myCode).AsNoTracking();
                return Ok(new
                {
                    isUpdate = isUpdate,
                    item = (await FormatIncidentRpCheck(query).ToListAsync()).FirstOrDefault(),
                    model = model
                });
                //return Success();
            }
            catch (Exception ex)
            {
                // //delete image when error
                // if (!string.IsNullOrWhiteSpace(model.LinkImage))
                // {
                //     uploadService.DeleteFileByUrl(model.LinkImage);
                // }

                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] IncidentRpCheck model)
        {
            try
            {

                var found = db.IncidentRpChecks.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;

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

        [HttpPut("status/{code}")]
        public async Task<IActionResult> UpdateStatus(string code, IncidentStatus status)
        {
            try
            {

                var found = db.IncidentRpChecks.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    if (found.Status == IncidentStatus.Success)
                    {
                        return Error("Vấn đề này đã hoàn tất, không thể thay đổi.");
                    }
                    found.Status = status;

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

        [HttpDelete("{code}")]
        public async Task<IActionResult> Delete(string code)
        {
            try
            {
                // var admin = User.IsInRole("Administrators");
                // var user = CurrentUser; //null or UserName
                var found = await db.IncidentRpChecks.FirstOrDefaultAsync(t => t.Code == code);
                if (found != null)
                {
                    if (found.Status == IncidentStatus.Success)
                    {
                        return Error("Đơn này đã hoàn tất, không thể xóa\n此表單已完成，無法刪除。");
                    }
                    //delete images
                    var images = found.Images;
                    if (!string.IsNullOrWhiteSpace(images))
                        await uploadService.DeleteFileByUrlRange(images.Split(";").ToList());

                    db.IncidentRpChecks.Remove(found);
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

        [HttpPost("updateImages")]
        public async Task<IActionResult> UpdateImages([FromBody] IncidentRpCheckBody model)
        {
            try
            {
                var myCode = "";
                //Kiểm tra nếu có thì cập nhật, ngược lại tự động thêm mới
                var found = await db.IncidentRpChecks.FirstOrDefaultAsync(t => t.Code == model.Code || (t.Creator == CurrentUserName && t.Status == IncidentStatus.Save));
                if (found != null)
                {
                    myCode = found.Code;
                    if (!string.IsNullOrWhiteSpace(model.LinkImage))
                    {
                        if (string.IsNullOrWhiteSpace(found.Images))
                            found.Images = model.LinkImage;
                        else
                        {
                            var arrImages = found.Images.Split(";");
                            if (!arrImages.Contains(model.LinkImage))
                            {
                                found.Images = (found.Images + ";" + model.LinkImage);
                            }
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(model.LinkImageRemove) && !string.IsNullOrWhiteSpace(found.Images))
                    {
                        var arrImages = found.Images.Split(";");
                        var arrayImageNews = arrImages.Where(t => t != model.LinkImageRemove);
                        if (arrayImageNews.Any())
                            found.Images = string.Join(";", arrayImageNews);
                        else found.Images = "";
                    }
                    await db.SaveChangesAsync();
                    if (!string.IsNullOrWhiteSpace(model.LinkImageRemove))
                    {
                        uploadService.DeleteFileByUrl(model.LinkImageRemove);
                    }
                }
                else
                {
                    return Error("Not found");
                }
                var query = db.IncidentRpChecks.Where(t => t.Code == myCode).AsNoTracking();
                return Ok(new
                {
                    item = (await FormatIncidentRpCheck(query).ToListAsync()).FirstOrDefault(),
                    LinkImage = model.LinkImage,
                    LinkImageRemove = model.LinkImageRemove
                });
                //return Success();
            }
            catch (Exception ex)
            {
                //delete image when error
                if (!string.IsNullOrWhiteSpace(model.LinkImage))
                {
                    uploadService.DeleteFileByUrl(model.LinkImage);
                }

                return Error(new
                {
                    Message = ex.Message,
                    Detail = ex
                });
            }
        }

    }
}