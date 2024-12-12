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
    public class CemsChecksController : BaseController
    {
        [HttpGet]
        public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "",
        string childCode = "", string parentCode = "", CemsStatus? status = null,
        DateTime? checkDate = null, string factoryCode = null, string stationCode = null)
        {
            try
            {
                var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 2);
                var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 8);

                var query = db.CemsChecks.Include(t => t.ParentFactory).Include(t => t.ChildrenFactory).Include(t => t.CemsCheckLists).Where(t =>
                (admin || adminDepart || t.Creator == CurrentUserName || t.Checker == CurrentUserName || t.Approver == CurrentUserName)
                && (admin || t.Status != CemsStatus.Save)
                && (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
                || t.Creator.Contains(search) || t.CreatorName.Contains(search)
                || t.Checker.Contains(search) || t.CheckerName.Contains(search)
                || t.Approver.Contains(search) || t.ApproverName.Contains(search))).AsNoTracking();

                //#Total
                var total = await query.CountAsync();

                if (status.HasValue)
                {
                    query = query.Where(t => t.Status == status.Value);
                }
                if (!string.IsNullOrWhiteSpace(factoryCode))
                {
                    query = query.Where(t => t.ParentCode == factoryCode);
                }
                if (!string.IsNullOrWhiteSpace(stationCode))
                {
                    query = query.Where(t => t.ChildrenCode == stationCode);
                }
                if (checkDate.HasValue)
                {
                    query = query.Where(t => t.CheckDate.Date == checkDate.Value.Date);
                }

                query = query.OrderByDescending(t => t.CheckDate);
                //#Size
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
                var list = await FormatCemsCheck(query).ToListAsync();

                if (page > 1 && list.Count == 0)
                {
                    return await GetList(page - 1, pageSize, search, childCode, parentCode, status, checkDate, factoryCode, stationCode);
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
                var query = db.CemsChecks.Where(t => t.Code == code).AsNoTracking();
                if (query.Any())
                {
                    return Ok((await FormatCemsCheck(query).ToListAsync()).FirstOrDefault());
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
        public async Task<IActionResult> CreateAuto([FromBody] CemsCheckBody model)
        {
            try
            {
                string myCode = "";
                bool isUpdate = true;
                ///
                //Lưu trình:
                //1.Nếu Status = chờ check Pending -> kiểm tra trước khi lưu -> gửi thông báo khi hoàn thành
                //1.1. Nếu Checker = null thì chuyển Status từ Pending (chủ quản trực tiếp) thành Signer (trưởng phòng/trưởng tổ kết án)
                //2.Nếu Status = Lưu tạm 
                //2.1: Tự động lưu hình ảnh cho các detail: mỗi lần có tải lên app 1 ảnh thì LinkImage,LinkCode sẽ gửi tới createAuto để lưu vào detail (nếu ko lưu được thì tự động xóa luôn)
                //2.2: Do người dùng nhấn nút lưu tạm (lưu chung bao gồm bill vs detail): không kiểm tra, có gì lưu đó.


                //#1.Nếu người dùng nhấn nút gửi (cho chủ quản trực tiếp phê duyệt) thì kiểm tra đầy đủ các trường quan trọng
                if (model.Status == CemsStatus.Pending)
                {
                    if (string.IsNullOrWhiteSpace(model.Approver))
                        return Error("Chưa nhập vào VNW chủ quản\n還沒有輸入主管的 VNW。");
                    model.ApproverName = await GetFullName(model.Approver);
                    if (string.IsNullOrWhiteSpace(model.ApproverName))
                        return Error(string.Format("{0} không có trong hệ thống.\n不在系统中。", model.Approver));

                    if (string.IsNullOrWhiteSpace(model.Checker))
                        model.Status = CemsStatus.Signer;
                    else
                        model.CheckerName = await GetFullName(model.Checker);
                }

                var checkDate = new DateTime(
                                            model.CheckDate.Year,
                                            model.CheckDate.Month,
                                            model.CheckDate.Day,
                                            Int32.Parse(model.CheckTime.Split(":").First()),
                                            Int32.Parse(model.CheckTime.Split(":").Last()),
                                            1);
                //Kiểm tra nếu có thì cập nhật, ngược lại tự động thêm mới
                var found = await db.CemsChecks.Include(t => t.CemsCheckLists).FirstOrDefaultAsync(t => t.Code == model.Code || (t.Creator == CurrentUserName && t.Status == CemsStatus.Save));
                if (found != null)
                {
                    myCode = found.Code;
                    //check detail
                    // if ((model.Status == CemsStatus.Pending) && found.CemsCheckLists.An(t => t.CemsType == CemsType.NoStatus) > 15)
                    // {
                    //     return Error("Phải kiểm tra ít nhất 10 dòng dữ liệu");
                    //     //return Error(string.Format("Dòng {0} vẫn chưa được kiểm tra.\n第{0}行还没有被检查。", found.CemsCheckLists.FirstOrDefault(t => t.CemsType == CemsType.NoStatus).Order));
                    // }
                    if ((model.Status == CemsStatus.Pending || model.Status == CemsStatus.Signer) && found.CemsCheckLists.Any(t => t.CemsType == CemsType.Default))
                    {
                        return Error(string.Format("Dòng {0} vẫn chưa được kiểm tra.\n第{0}行还没有被检查。", found.CemsCheckLists.FirstOrDefault(t => t.CemsType == CemsType.Default).Order));
                    }
                    //
                    found.ParentCode = model.ParentCode;//factory
                    found.ChildrenCode = model.ChildrenCode;//station
                    found.CheckDate = checkDate;
                    //
                    if (!model.IsFirst)
                    {
                        found.Checker = model.Checker;
                        found.CheckerName = model.CheckerName;
                        found.Approver = model.Approver;
                        found.ApproverName = model.ApproverName;
                    }

                    //tránh trường hợp mở form ban đầu mà ko thể gán status (ko gán nên status bị = 0)
                    if (model.Status == CemsStatus.Save || model.Status == CemsStatus.Pending || model.Status == CemsStatus.Signer)
                        found.Status = model.Status;
                    //
                    // //detail
                    // var oldLists = found.CemsCheckLists;
                    // if(oldLists.Any()){
                    //     db.CemsCheckLists.RemoveRange(oldLists);
                    // }
                    // found.CemsCheckLists = new List<CemsCheckList>();
                    // if (model.List.Any())
                    // {
                    //     int stt = 0;
                    //     foreach (var item in model.List)
                    //     {
                    //         stt++;
                    //         var listCode = string.Format("{0}{1}{2}", CurrentUser.DepartmentCode.Substring(0, 2), DateTime.Now.ToString("yyyyMMdd-HHmmssf"), stt.ToString("D2")); //BP-2024-09-17-1404-40-66-TT
                    //         found.CemsCheckLists.Add(new CemsCheckList
                    //         {
                    //             Code = listCode,
                    //             CemsCheckCode = found.Code,
                    //             //
                    //             CemsType = item.CemsType,
                    //             Reason = item.Reason,
                    //             ProblemSolve = item.ProblemSolve,
                    //             Images = item.Images,
                    //             //
                    //             ParentCode = item.ParentCode,
                    //             ChildrenCode = item.ChildrenCode
                    //         });
                    //     }
                    // }
                    // //images
                    // if (!string.IsNullOrWhiteSpace(model.LinkImage))
                    // {

                    // }

                    await db.SaveChangesAsync();
                }
                else
                {
                    string code = string.Format("{0}{1}", CurrentUser.DepartmentCode.Substring(0, 2), DateTime.Now.ToString("yyyyMMdd-HHmmssf")); //BP-2024-09-17-1404-40-66
                    myCode = code;
                    isUpdate = false;

                    var myCemsCheck = new CemsCheck
                    {
                        Code = code,
                        ParentCode = model.ParentCode,//factory
                        ChildrenCode = model.ChildrenCode,//station
                                                          //
                        Creator = CurrentUserName,
                        CreatorName = CurrentUser.FullName,
                        //
                        CheckDate = checkDate,
                        CreateDate = DateTime.Now,
                        Status = CemsStatus.Save
                    };

                    if (!string.IsNullOrWhiteSpace(model.Checker))
                    {
                        myCemsCheck.Checker = model.Checker;
                        myCemsCheck.CheckerName = await GetFullName(model.Checker);
                    }
                    if (!string.IsNullOrWhiteSpace(model.Approver))
                    {
                        myCemsCheck.Approver = model.Approver;
                        myCemsCheck.ApproverName = await GetFullName(model.Approver);
                    }

                    // //detail
                    myCemsCheck.CemsCheckLists = new List<CemsCheckList>();
                    var tempList = db.CemsCheckTemps.Include(t => t.Parent).Include(t => t.Childs).Where(t => !string.IsNullOrWhiteSpace(t.ParentCode)).ToList();
                    int stt = 0;
                    tempList.ForEach(item =>
                    {
                        stt++;
                        var listCode = string.Format("{0}{1}{2}", CurrentUser.DepartmentCode.Substring(0, 2), DateTime.Now.ToString("yyyyMMdd-HHmmssf"), stt.ToString("D2")); //BP-2024-09-17-1404-40-66-TT
                        myCemsCheck.CemsCheckLists.Add(new CemsCheckList
                        {
                            Code = listCode,
                            Order = stt,
                            CemsCheckCode = code,
                            //
                            CemsType = CemsType.Default,// item.CemsType,
                                                        // Reason = item.Reason,
                                                        // ProblemSolve = item.ProblemSolve,
                                                        // Images = item.Images,
                                                        //
                            ParentCode = item.ParentCode,
                            ChildrenCode = item.Code
                        });
                    });

                    db.CemsChecks.Add(myCemsCheck);
                    await db.SaveChangesAsync();
                }
                //
                var query = db.CemsChecks.Include(t => t.ParentFactory).Include(t => t.ChildrenFactory).Include(t => t.CemsCheckLists)
                .Where(t => t.Code == myCode).AsNoTracking();
                return Ok(new
                {
                    isUpdate = isUpdate,
                    item = (await FormatCemsCheck(query).ToListAsync()).FirstOrDefault(),
                    model = model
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

        //
        [HttpPut("{code}")]
        public async Task<IActionResult> Update(string code, [FromBody] CemsCheck model)
        {
            try
            {

                var found = db.CemsChecks.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    found.Code = model.Code;

                    found.ParentCode = model.ParentCode;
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
        public async Task<IActionResult> UpdateStatus(string code, CemsStatus status)
        {
            try
            {

                var found = db.CemsChecks.FirstOrDefault(t => t.Code == code);

                if (found != null)
                {
                    if (string.IsNullOrWhiteSpace(found.Checker) && status == CemsStatus.Pending)
                    {
                        status = CemsStatus.Signer;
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
                var found = await db.CemsChecks.Include(t => t.CemsCheckLists).FirstOrDefaultAsync(t => t.Code == code);
                if (found != null)
                {
                    if (found.Status == CemsStatus.Success)
                    {
                        return Error("Đơn này đã hoàn tất, không thể xóa");
                    }
                    //delete images
                    if (found.CemsCheckLists.Any())
                    {
                        var listImages = found.CemsCheckLists.Where(t => !string.IsNullOrWhiteSpace(t.Images)).Select(t => t.Images).ToList();
                        if (listImages.Any())
                            foreach (var images in listImages)
                            {
                                if (!string.IsNullOrWhiteSpace(images))
                                    await uploadService.DeleteFileByUrlRange(images.Split(";").ToList());
                            }
                    }

                    db.CemsCheckLists.RemoveRange(found.CemsCheckLists);
                    db.CemsChecks.Remove(found);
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

    }
}