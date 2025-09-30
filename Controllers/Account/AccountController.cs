using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/account")]
    public class AccountController : BaseController
    {
        public AccountController()
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var securityStamp = User.Claims
                    .Where(c => c.Type == "AspNet.Identity.SecurityStamp")
                    .Select(c => c.Value).FirstOrDefault();

                var username = User.Identity.Name;
                var query = db.Users.Where(user =>
                   user.UserName == username &&
                   user.Status == IdentityStatus.Active &&
                   user.SecurityStamp == securityStamp &&
                   user.LockoutEnd == null);

                var info = await FormatAccount(query).FirstOrDefaultAsync();
                if (info == null)
                {
                    return Error("Account does not exist or has changed the password");
                }

                return Ok(info);
            }
            catch (Exception ex)
            {
                return Error(ex.Message);
            }
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UserProfileBody body)
        {
            var uname = User.Identity.Name;

            // if (await db.Users.AnyAsync (u => u.UserName != uname && u.Email == body.Email)) {
            //     return Error ("Email already exists, please choose another.");
            // }

            var user = await userManager.FindByNameAsync(uname);

            if (user != null)
            {
                //user.Email = body.Email;
                user.FullName = body.FullName;
                // user.LastName = body.LastName;
                // user.FirstName = body.FirstName;
                user.Description = body.Description;
                // user.Gender = body.Gender;
                // user.Birthdate = body.Birthdate;
                user.PhoneNumber = body.Phone;

                await userManager.UpdateAsync(user);
                //await userManager.UpdateNormalizedEmailAsync (user);

                //await db.SaveChangesAsync();

                await AddLogAsync(user.Id, LogObject.Account, LogType.Update, "Update account " + user.FullName);

                return await GetProfile();
            }

            return Error("Object does not exist");
        }

        [HttpPost("password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordBody body)
        {
            // //#TODO: Tương lai thay đổi mã nhà thầu
            // if(CurrentUser.UserName.Substring(0,1)!="C"){
            //     return BadRequest ("OA系統：不能更改密碼。(OA báo: Không thể thay đổi mật khẩu) call help: 1504 - Hoang Anh");
            // }

            try
            {
                if (body.NewPassword == body.RePassword)
                {
                    var result = await userManager.ChangePasswordAsync(CurrentUser, body.Password, body.NewPassword);

                    if (result.Succeeded)
                    {
                        //await AddLogAsync (CurrentUserId, LogObject.Account, LogType.Update, CurrentUser.FullName + " đổi nhật mật khẩu ");
                        return Success();
                    }
                    return IdentityError(result);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message,
                    message = ex.Message,
                    detail = ex.Message
                });
            }

            return BadRequest("Password is incorrect");
        }

        [AllowAnonymous]
        [HttpPost("resetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordBody body)
        {
            if (ModelState.IsValid)
            {
                var user = await userManager.FindByEmailAsync(body.Email);
                if (user != null)
                {
                    //Gửi email khôi phục
                    if (string.IsNullOrEmpty(body.Code))
                    {
                        var token = System.Net.WebUtility.UrlEncode(await userManager.GeneratePasswordResetTokenAsync(user));
                        //send token to email

                        string content = @"
                            <p>Xin chào {0},</p>
                            <br/>
                            <p>Chúng tôi vừa nhận được yêu cầu khôi phục mật khẩu từ bạn, nếu đây không phải là 
                            hành động được thực hiện bởi chính bạn vui lòng bỏ qua email này, để tiếp tục hãy bấm vào đường 
                            link bên dưới để thực hiện khôi phục mật khẩu.</p>
                            <p><a href=""{1}?code={2}&email={3}"">{1}</a></p>
                            <p>Trân trọng</p>
                            <br/>
                            <hr/>
                            <small>Email được gửi tự động, vui lòng không trả lời email này</small>
                        ";

                        // string href = HomeUrl("/reset-password");

                        await AddLogAsync(CurrentUserId, LogObject.Account, LogType.RequestResetPassword, user.FullName + " yêu cầu khôi phục mật khẩu ");

                        return Success();
                    }
                    //Khôi phục
                    else
                    {

                        var result = await userManager.ResetPasswordAsync(user, body.Code, body.NewPassword);
                        if (result.Succeeded)
                        {
                            await AddLogAsync(CurrentUserId, LogObject.Account, LogType.ResetPassword, user.FullName + " reset mật khẩu mới");

                            return Success();
                        }

                        return IdentityError(result);
                    }
                }

                return Error("Email does not exist");
            }

            return ModelError();
        }

        [HttpPost("avatar/{id}")]
        public async Task<IActionResult> UpdateAvatar(int id, [FromBody] Attachment body)
        {
            var profile = await db.Users.FindAsync(id);

            if (profile != null)
            {
                if (!string.IsNullOrWhiteSpace(body.Url))
                {
                    if (!string.IsNullOrWhiteSpace(profile.Avatar))
                    {
                        uploadService.DeleteFileByUrl(profile.Avatar);
                    }

                    profile.Avatar = body.Url;

                    if (!string.IsNullOrWhiteSpace(body.UrlRoot))
                    {
                        profile.AvatarRoot = body.UrlRoot;
                    }

                    await db.SaveChangesAsync();

                    return Success();
                }
                return Error("The path is not valid");
            }

            return Error("Account does not exist");
        }

        [HttpPost("logout")]
        //[ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var user = await userManager.GetUserAsync(User);
                if (user != null)
                {
                    // Thay đổi SecurityStamp của người dùng
                    await userManager.UpdateSecurityStampAsync(user);
                }

                // Đăng xuất người dùng
                await signInManager.SignOutAsync();

                // Trả về JSON response
                //return Json(new { success = true, message = "Logged out successfully." });
            }
            catch
            {

            }
            return Success();
        }

        /// <summary>
        /// đồng bộ cho fhs note 20250717
        /// </summary>
        /// <returns></returns>
        [HttpGet("getAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var query = db.Users.Where(t => t.Status == IdentityStatus.Active && t.Id > 3 && (t.UserName.StartsWith("VNW")));// || t.UserName.StartsWith("C")
                return Ok(FormatUserSmallInfo(query));

            }
            catch (Exception ex)
            {
                return Error(new
                {
                    message = ex.Message,
                    ex = ex
                });
            }
        }
    }
}