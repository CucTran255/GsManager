using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.ExtendedProperties;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace GsHoangAnh.Api.Controllers
{
    [AllowAnonymous]
    public class TokenController : BaseController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private CommonService _commonService;

        private readonly HttpClient _client = new HttpClient();

        public TokenController(UserManager<ApplicationUser> userManager, CommonService commonService,
            RoleManager<Role> roleManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _commonService = commonService;
            _client = new HttpClient();
            _client.BaseAddress = new Uri("https://www.fhs.com.tw/fhs_covid_api/"); // Thay đổi địa chỉ cơ sở của máy chủ thứ 1

        }

        public async Task<bool> SyncFromCheckUserAPI(LoginViewModel model)
        {

            var ok = false;
            try
            {
                string apiUrl = $"https://www.fhs.com.tw/fhs_covid_api/checkUser?userName={model.UserName}&password={model.Password}&check=false";
                var response = await _client.GetAsync(apiUrl);

                if (!response.IsSuccessStatusCode)
                    return false;

                var json = await response.Content.ReadAsStringAsync();
                var external = JsonConvert.DeserializeObject<CheckUserResponse>(json);

                // call API 1
                ok = (external?.isValid == true);
                if (!ok)
                {
                    // Gọi API 2 nếu API 1 thất bại
                    using var secondApiClient = new HttpClient();

                    var secondApiUrl = "https://www.fhs.com.tw/LogonAuthN/AccountNT";

                    var jsonBody = new { username = model.UserName, password = model.Password };

                    // Serialize to JSON
                    var jsonString = System.Text.Json.JsonSerializer.Serialize(jsonBody);
                    var httpContent = new StringContent(
                        jsonString,
                        Encoding.UTF8,
                        "application/json"
                    );

                    var secondResponse = await secondApiClient.PostAsync(secondApiUrl, httpContent);

                    var content = await secondResponse.Content.ReadAsStringAsync();

                    // Nếu cần log
                    Console.WriteLine("Response:\n" + content);
                    if (secondResponse.IsSuccessStatusCode)
                    {
                        // Parse JSON thành object
                        using var doc = JsonDocument.Parse(content);
                        var root = doc.RootElement;

                        ok = root.GetProperty("success").GetBoolean();
                    }
                }

                if (ok && external.user != null)
                {
                    var u = external.user;
                    var user = await _userManager.FindByNameAsync(u.userName);
                    if (user == null)
                    {
                        user = new ApplicationUser
                        {
                            UserName = u.userName,
                            FullName = u.fullName ?? "",
                            DepartmentCode = u.departmentCode ?? "",
                            DepartmentName = u.departmentName ?? "",
                            Gender = u.sex == "女" ? Gender.Female : Gender.Male,
                            Birthday = u.birthday,
                            PhoneNumber = u.phoneNumber ?? "",
                            Status = IdentityStatus.Active,
                            EmailConfirmed = true,
                            JoinDate = DateTime.Now,
                            CompanyCode = u.companyCode,
                            IsPc = (u.updater == "OA-PC")
                        };

                        var createResult = await _userManager.CreateAsync(user, model.Password);
                        return createResult.Succeeded;
                    }
                    else
                    {
                        user.FullName = u.fullName ?? user.FullName;
                        user.DepartmentCode = u.departmentCode ?? user.DepartmentCode;
                        user.DepartmentName = u.departmentName ?? user.DepartmentName;
                        user.Gender = u.sex == "女" ? Gender.Female : Gender.Male;
                        user.PhoneNumber = u.phoneNumber ?? user.PhoneNumber;
                        user.IsPc = (u.updater == "OA-PC");

                        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                        var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, model.Password);
                        if (!resetResult.Succeeded)
                            return false;

                        await _userManager.UpdateAsync(user);
                        ok = true;
                    }
                }
            }
            catch (Exception ex)
            {
                // Ghi log nếu cần
            }
            return ok;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Generate([FromBody] LoginViewModel model)
        {
            int stepError = -1;
            var ok = false;
            if (model.UserName.ToUpper().Substring(0, 3) == "VNW" || (model.UserName.ToUpper().Substring(0, 1) == "C" && model.UserName.Length == 6))
            {
                //await GetUserInfoFromServerDMZ(model);
                ok = await SyncFromCheckUserAPI(model); // "updater": "OA-PC"
            }
            try
            {
                //block users:
                var blocks = ReadBlockedUsers();
                if (blocks != null && blocks.Any(t => t.Trim().ToUpper() == model.UserName.Trim().ToUpper()))
                    return Error("Máy chủ đang bảo hành. Call: 1502!");
                var dateNow = DateTime.Now;
                //#s1 Máy chủ đang bảo hành. Call: 1502
                var result = TokenProviderResolverResult.Success;
                stepError = 1;
                var user = await _userManager.FindByNameAsync(model.UserName);

                if (user != null)
                {
                    stepError = 2;
                    if (user.Status != IdentityStatus.Active)
                    {
                        result = TokenProviderResolverResult.NotActive;
                    }
                    else if (!ok && user.IsPc)
                    {
                        result = TokenProviderResolverResult.WrongUsernameOrPassword;
                    }
                    else if (!await _signInManager.CanSignInAsync(user))
                    {
                        result = TokenProviderResolverResult.CannotSignin;
                    }
                    else if (_userManager.SupportsUserLockout && await _userManager.IsLockedOutAsync(user))
                    {
                        result = TokenProviderResolverResult.LockedOut;
                    }
                    else if (await _userManager.CheckPasswordAsync(user, model.Password))
                    {
                        if (_userManager.SupportsUserLockout)
                        {
                            await _userManager.ResetAccessFailedCountAsync(user);
                            await _userManager.SetLockoutEndDateAsync(user, null);
                            result = TokenProviderResolverResult.Success;
                        }
                    }
                    else if (!user.EmailConfirmed)
                    {
                        result = TokenProviderResolverResult.EmailNotConfirmed;
                    }
                    else
                    {
                        await _userManager.AccessFailedAsync(user);
                        result = TokenProviderResolverResult.WrongUsernameOrPassword;
                    }
                }
                else
                {
                    stepError = 5;
                    result = TokenProviderResolverResult.WrongUsernameOrPassword;
                }


                if (result != TokenProviderResolverResult.Success)
                {
                    stepError = 8;
                    string error = "";
                    switch (result)
                    {
                        case TokenProviderResolverResult.NotActive:
                            error = "Tài khoản đã ngừng hoạt động"; break;
                        case TokenProviderResolverResult.CannotSignin:
                            error = "Tài khoản không thể đăng nhập"; break;
                        case TokenProviderResolverResult.LockedOut:
                            error = "Tài khoản đang bị tạm khóa"; break;
                        case TokenProviderResolverResult.WrongUsernameOrPassword:
                            error = "Tài khoản hoặc mật khẩu không đúng"; break;
                        case TokenProviderResolverResult.EmailNotConfirmed:
                            error = "Tài khoản chưa xác thực email"; break;
                    }
                    return Error(new
                    {
                        message = error ?? "Đăng nhập thất bại"
                    });
                }
                else
                {
                    stepError = 12;
                    var now = DateTime.UtcNow;

                    var roles = _roleManager.Roles.Where(r =>
                        r.Users.Any(u => u.UserId == user.Id) && r.Status == IdentityStatus.Active).Select(r => r.Name).ToList();

                    var claims = new List<Claim>{
                    new Claim(ClaimTypes.NameIdentifier,  user.Id.ToString()),
                    new Claim(ClaimTypes.Name,  user.UserName),
                    new Claim("AspNet.Identity.SecurityStamp",  user.SecurityStamp),
                    new Claim(JwtRegisteredClaimNames.Sub,  user.UserName),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(DateTime.Now).ToUniversalTime().ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                };
                    stepError = 14;
                    claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

                    // Specifically add the jti (nonce), iat (issued timestamp), and sub (subject/user) claims.
                    // You can add other claims here, if you want:

                    var expires = model.Mobile ? now.Add(TimeSpan.FromDays(365)) :
                        model.Remember ? now.Add(TimeSpan.FromDays(15)) : now.Add(TimeSpan.FromDays(1));

                    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("Chỉ thiên hạ mới trầm trồ, còn ta thì không."));
                    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
                    stepError = 18;
                    // Create the JWT and write it to a string
                    var jwt = new JwtSecurityToken(
                        issuer: "GS",
                        audience: "GS",
                        claims: claims,
                        notBefore: now,
                        expires: expires,
                        signingCredentials: creds
                    );
                    stepError = 20;
                    var encodedJwt = new JwtSecurityTokenHandler().WriteToken(jwt);

                    // await _commonService.LogHelper.AddLogAsync(user.Id, user.Id, LogObject.User, LogType.Login, "Đăng nhập");

                    return Json(new
                    {
                        access_token = encodedJwt,
                        expires_in = expires,
                        user = new
                        {
                            Id = user.Id,
                            UserName = user.UserName,
                            FullName = user.FullName,
                            DepartmentCode = user.DepartmentCode,
                            DepartmentName = user.DepartmentName,
                            CompanyCode = user.CompanyCode,
                            Phone = user.PhoneNumber,
                            Avatar = user.Avatar,
                            JoinDate = user.JoinDate,
                            Birthday = user.Birthday,
                            Status = user.Status,
                            roleIds = _roleManager.Roles.Where(r => r.Users.Any(u => u.UserId == user.Id)).Select(r => r.Id).ToList()
                        },

                    });
                }

            }
            catch (Exception ex)
            {
                var mess = ex.Message;
                return Error(stepError + ". Chụp ảnh gửi zalo 0941.730.123 - Máy chủ quá tải... Thử đăng nhập lại sau 30 phút: " + mess);
            }
        }

        public static List<string> ReadBlockedUsers()
        {
            string filePath = "block-user.txt";
            var result = new List<string>();

            if (!System.IO.File.Exists(filePath))
            {
                return null;
            }

            // Đọc toàn bộ nội dung file
            string content = System.IO.File.ReadAllText(filePath);

            // Tách chuỗi theo dấu ';'
            var items = content.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            // Lọc các giá trị bắt đầu bằng "VNW"
            foreach (var item in items)
            {
                string trimmed = item.Trim();
                if (!string.IsNullOrEmpty(trimmed) && trimmed.StartsWith("VNW", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }
        public string EncryptionDesUser(string desUser)
        {
            string code1 = "eyJhbGci5UzI1NiI1cCI6IkpXVCJ9";
            string code2 = "H2BBuijU6s";
            string code3 = "2BBurRsi5qloDiXRem";
            try
            {
                int n = desUser.Length;
                if (n < 6)
                    return code1 + desUser + code3;
                //
                string f3 = desUser.Substring(2, 1);
                string f2 = desUser.Substring(1, 1);
                string f1 = desUser.Substring(0, 1);
                //
                string l3 = desUser.Substring(n - 1, 1);
                string l2 = desUser.Substring(n - 2, 1);
                string l1 = desUser.Substring(n - 3, 1);
                //
                string m = desUser.Substring(3, n - 6);

                return (code1 + f1 + code1 + f2 + code2 + f3 + code3 + m + l1 + code2 + l2 + code3 + l3);
            }
            catch
            {
                return code1 + desUser + code3;
            }
        }


        public async Task<bool> GetUserInfoFromServerDMZ(LoginViewModel model)
        {
            string url = "https://www.fhs.com.tw/fhs_covid_api/api/user3s/login";
            var json = JsonConvert.SerializeObject(model);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.PostAsync(url, content);

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();
                    //var rs = Json(JsonConvert.DeserializeObject<ApplicationUser>(responseBody));
                    ApplicationUser rs = JsonConvert.DeserializeObject<ApplicationUser>(responseBody);
                    var appUser = new ApplicationUser
                    {
                        UserName = model.UserName,
                        //JoinDate = DateTime.Now,
                        Status = IdentityStatus.Active,
                        PhoneNumber = rs.PhoneNumber,
                        FullName = rs.FullName,
                        // DepartmentCode = rs.DepartmentCode,
                        // DepartmentName = rs.DepartmentName,
                        //Avatar = rs.Avatar,
                        CompanyCode = rs.CompanyCode,
                        JoinDate = rs.JoinDate,
                        Birthday = rs.Birthday,
                        Description = rs.Description,
                        EmailConfirmed = true
                    };
                    var user = await _userManager.FindByNameAsync(model.UserName.ToUpper().Trim());
                    if (user != null)
                    {
                        if (string.IsNullOrWhiteSpace(user.PhoneNumber) && (!string.IsNullOrWhiteSpace(rs.PhoneNumber)))
                            user.PhoneNumber = rs.PhoneNumber;
                        // if (model.UserName != "C56288" && !string.IsNullOrWhiteSpace(rs.FullName))
                        //     user.FullName = rs.FullName;
                        if (string.IsNullOrWhiteSpace(user.DepartmentCode) && (!string.IsNullOrWhiteSpace(rs.DepartmentCode)))
                            user.DepartmentCode = rs.DepartmentCode;
                        if (string.IsNullOrWhiteSpace(user.DepartmentName) && (!(string.IsNullOrWhiteSpace(rs.DepartmentName))))
                            user.DepartmentName = rs.DepartmentName;
                        if (string.IsNullOrWhiteSpace(user.CompanyCode) && (!string.IsNullOrWhiteSpace(rs.CompanyCode)))
                            user.CompanyCode = rs.CompanyCode;
                        //user.JoinDate = rs.JoinDate;
                        //user.Birthday = rs.Birthday;
                        user.DesUser = EncryptionDesUser(model.Password);
                        if (!string.IsNullOrWhiteSpace(user.DesUser) && user.DesUser.Length > 299)
                        {
                            user.DesUser = "MORE";
                        }

                        await userManager.UpdateAsync(user);

                        //var response2 = await _client.PostAsync("https://www.fhs.com.tw/fhs_covid_api/api/user3s/login2", content);
                        var response2 = await _client.PostAsync("https://www.fhs.com.tw/fhs_covid_api/token", content);
                        if (response2.IsSuccessStatusCode)
                        {
                            var token = await userManager.GeneratePasswordResetTokenAsync(user);
                            var result = await userManager.ResetPasswordAsync(user, token, model.Password);
                        }
                    }
                    else
                    {
                        var response2 = await _client.PostAsync("https://www.fhs.com.tw/fhs_covid_api/api/user3s/login2", content);
                        if (response2.IsSuccessStatusCode)
                        {
                            var createResult = await userManager.CreateAsync(appUser, model.Password);
                        }
                        else
                        {
                            //var createResult = await userManager.CreateAsync(appUser, "123456");
                        }
                    }
                }
                catch { }
                return true;
                //var result = response.Content.ReadAsByteArrayAsync().Result;
            }
            return false;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> GenerateX([FromBody] LoginViewModel model)
        {
            int stepError = -1;
            var ok = false;
            try
            {
                var dateNow = DateTime.Now;
                //#s1
                var userErrors = options.GetOption<string>("userErrors", "");
                if (!string.IsNullOrWhiteSpace(userErrors))
                {
                    if (userErrors.ToUpper().Contains(model.UserName))
                        return Error(new
                        {
                            Error = true,
                            Message = "Login error! (call 1504)",//PC of OA: Unable to process at this time. please wait...
                                                                 //UserErrors = userErrors
                        });
                }
                //e1

                if (!ModelState.IsValid)
                {
                    return Error(new
                    {
                        error = "Username or password invalid",
                        message = "Tên đăng nhập hoặc mật khẩu không đúng (用戶名或密碼不正確)" //Username or password is incorrect 
                    });
                }
                ok = CheckUserServer(model.UserName, model.Password);
                // var codes = new List<string>() { "N", "C", "VNW", "ADM" };               
                stepError = 0;
                //#1.init
                var result = TokenProviderResolverResult.Success;
                var user = await _userManager.FindByNameAsync(model.UserName);

                stepError = 3;
                if (user == null)
                {
                    return Error("Mã thẻ bạn nhập đã sai (This account does not exist) - Zalo: 0941.730.123");
                }
                else //Cập nhật lại thông tin bộ phận
                {
                    //#s1
                    if (model.AppId == 1)
                    {
                        var useApp = options.GetOption<string>("useApp", "");
                        if (((!string.IsNullOrWhiteSpace(useApp) && useApp.ToUpper().Contains(model.UserName.ToUpper())) || useApp.ToUpper().Contains("ALL")))
                        {
                            //var linkApp = "Xin hãy đăng nhập tại ứng dụng mới. Copy: http://113.160.179.12:8088/fhs";
                            var roles = db.UserRoles.Where(t => t.UserId == user.Id).AsNoTracking();
                            if (!roles.Any())
                                return Error(new
                                {
                                    Error = true,
                                    Message = "Login error! (call 1502)",//Thông tin đăng nhập không đúng. \n(Zalo: 0987.910.151)
                                                                         //UserErrors = userErrors
                                });
                        }
                    }
                    //e2

                    //# 
                    stepError = 7;
                    //Notify: cho tài khoản nghỉ việc bị khóa
                    if (user.Status != IdentityStatus.Active)
                    {
                        return Error(new
                        {
                            error = "Account block",
                            message = "Mã thẻ này đã được khóa (Your account has been locked) - Zalo: 0941.730.123 (帳戶被鎖定)" //Your account is blocked
                        });
                    }

                    stepError = 9;
                    //Dùng chung 
                    ok = CheckUserServer(model.UserName, model.Password);
                    //#s3:Cập nhật lại thông tin  
                    if (ok)
                    {
                        //user.Updater = "OA-PC";
                        stepError = 11;
                        user.Description = EncryptionPassword(model.Password);
                        //#s:5 Không sử dụng Password OA (dành cho những người bị lộ mất mk OA)
                        stepError = 71;
                        var notUserOAs = options.GetOption<string>("notUserOAs", ".");
                        if (notUserOAs.ToUpper().Contains(model.UserName.ToUpper()))
                        {
                            ok = false;
                        }
                        //#e:5
                    }
                    else if (model.UserName.Substring(0, 1) == "C")
                    {
                        stepError = 12;
                        user.Description = EncryptionPassword(model.Password);
                    }
                    // stepError = 13;
                    // //web = 1 - salary = 2  - androidOld =  3 - android = 4 - ios = 5
                    // switch (model.AppId)
                    // {
                    //     case 1:
                    //         user.AppId = model.AppId;
                    //         break;
                    //     case 5:
                    //         user.AppId = model.Device == "ios" ? 5 : 4;
                    //         break;
                    //     default:
                    //         user.AppId = model.Mobile ? 3 : 2;
                    //         break;
                    // }
                    // //
                    stepError = 14;
                    await userManager.UpdateAsync(user);
                    //#e3
                }
                // try
                // {
                //     if (user.AppId == 2)
                //     {
                //         var allowSalary = options.GetOption<string>("allowSalary", "");

                //         if (((!string.IsNullOrWhiteSpace(allowSalary) && allowSalary.ToUpper().Contains(model.UserName.ToUpper())) || allowSalary.ToUpper().Contains("ALL")))
                //         {
                //             if (allowSalary.ToUpper().Contains(model.UserName) || allowSalary.ToUpper() == "ALL")
                //                 return Error(new
                //                 {
                //                     Error = true,
                //                     Message = "Zalo: 0987.910.151",
                //                     //allowSalary = allowSalary
                //                 });
                //         }
                //     }
                // }
                // catch { }

                //#2.check server (Nhân viên Formosa)
                if (ok && (model.UserName.Substring(0, 3).ToUpper() == "VNW" || model.UserName.Substring(0, 1).ToUpper() == "N"))
                {
                    stepError = 15;
                    //success => add db else change result
                    //exist account
                    if (!user.Description.Contains(model.Password))
                    {
                        stepError = 17;
                        var token = await userManager.GeneratePasswordResetTokenAsync(user);
                        await userManager.ResetPasswordAsync(user, token, model.Password);
                    }
                }
                //#endregion 2

                //#region 3. Dành cho nhà thầu
                // if (model.UserName.Substring(0, 1).ToUpper() == "C")
                // {
                // }
                //endregion 3

                //user = await _userManager.FindByNameAsync(model.UserName);
                stepError = 19;
                if (result == TokenProviderResolverResult.Success)
                    //#4 check account db
                    if (user.Status != IdentityStatus.Active)
                    {
                        result = TokenProviderResolverResult.NotActive;
                    }
                    else if (!await _signInManager.CanSignInAsync(user))
                    {
                        result = TokenProviderResolverResult.CannotSignin;
                    }
                    else if (_userManager.SupportsUserLockout && await _userManager.IsLockedOutAsync(user))
                    {
                        result = TokenProviderResolverResult.LockedOut;
                    }
                    else if (await _userManager.CheckPasswordAsync(user, model.Password))
                    {
                        stepError = 21;
                        if (_userManager.SupportsUserLockout)
                        {
                            await _userManager.ResetAccessFailedCountAsync(user);
                            await _userManager.SetLockoutEndDateAsync(user, null);
                            result = TokenProviderResolverResult.Success;
                        }
                    }
                    else
                    {
                        stepError = 2;
                        await _userManager.AccessFailedAsync(user);
                        result = TokenProviderResolverResult.WrongUsernameOrPassword;
                    }
                stepError = 25;
                if (result != TokenProviderResolverResult.Success)
                {
                    string error = "";
                    switch (result)
                    {
                        case TokenProviderResolverResult.NotActive:
                            error = "Tài khoản không còn hoạt động (不活躍)";
                            break;
                        case TokenProviderResolverResult.CannotSignin:
                            error = "Tài khoản này không được phép đăng nhập";
                            break;
                        case TokenProviderResolverResult.LockedOut:
                            error = "Đăng nhập quá nhiều lần, tài khoản đã bị khóa tạm thời (帳戶被鎖定)";
                            break;
                        case TokenProviderResolverResult.WrongUsernameOrPassword:
                            error = "Mật khẩu không chính xác (用戶名或密碼不正確)";
                            break;
                        case TokenProviderResolverResult.OaNotSuccess:
                            error = "OA: Username or password is incorrect (用戶名或密碼不正確)";
                            break;
                    }
                    stepError = 27;
                    return Error(new
                    {
                        //error = "Login failed",
                        message = string.Format("{0} ({1})", error, stepError)
                    });
                }
                else
                {
                    var now = DateTime.UtcNow;
                    stepError = 33;
                    var roles = _roleManager.Roles.Where(r =>
                       r.Users.Any(u => u.UserId == user.Id) && r.Status == IdentityStatus.Active
                    ).Select(r => r.Name).ToList();

                    var claims = new List<Claim> {
                    new Claim (ClaimTypes.NameIdentifier, user.Id.ToString ()),
                    new Claim (ClaimTypes.Name, user.UserName),
                    new Claim ("AspNet.Identity.SecurityStamp", user.SecurityStamp),
                    new Claim (JwtRegisteredClaimNames.Sub, user.UserName),
                    new Claim (JwtRegisteredClaimNames.Jti, Guid.NewGuid ().ToString ()),
                    new Claim (JwtRegisteredClaimNames.Iat, new DateTimeOffset (DateTime.Now).ToUniversalTime ().ToUnixTimeSeconds ().ToString (), ClaimValueTypes.Integer64),
                };
                    stepError = 37;
                    claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
                    stepError = 41;
                    // Specifically add the jti (nonce), iat (issued timestamp), and sub (subject/user) claims.
                    // You can add other claims here, if you want:

                    var expires = model.Mobile ? now.Add(TimeSpan.FromDays(3)) :
                        model.Remember ? now.Add(TimeSpan.FromDays(7)) : now.Add(TimeSpan.FromDays(1));
                    stepError = 43;
                    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("Chỉ thiên hạ mới trầm trồ, còn ta thì không."));
                    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                    // Create the JWT and write it to a string
                    var jwt = new JwtSecurityToken(
                        issuer: "GS",
                        audience: "GS",
                        claims: claims,
                        notBefore: now,
                        expires: expires,
                        signingCredentials: creds
                    );
                    stepError = 47;
                    var encodedJwt = new JwtSecurityTokenHandler().WriteToken(jwt);
                    // if (user.Id != 1)
                    //     await _commonService.LogHelper.AddLogAsync(user.Id, user.Id, LogObject.User, LogType.Login, "Login");
                    stepError = 51;//
                    return Json(new
                    {
                        access_token = encodedJwt,
                        expires_in = expires,
                        user = user
                    });
                }
            }
            catch (Exception ex)
            {
                var mess = ex.Message;
                return Error(stepError + ". Chụp ảnh gửi zalo 0941.730.123 - Máy chủ quá tải... Thử đăng nhập lại sau 30 phút: " + mess);
            }
        }

        public string EncryptionPassword(string password)
        {
            string code1 = "eyJhbGci5UzI1NiI1cCI6IkpXVCJ9";
            string code2 = "H2BBuijU6s";
            string code3 = "2BBurRsi5qloDiXRem";
            try
            {
                int n = password.Length;
                if (n < 6)
                    return code1 + password + code3;
                //
                string f3 = password.Substring(2, 1);
                string f2 = password.Substring(1, 1);
                string f1 = password.Substring(0, 1);
                //
                string l3 = password.Substring(n - 1, 1);
                string l2 = password.Substring(n - 2, 1);
                string l1 = password.Substring(n - 3, 1);
                //
                string m = password.Substring(3, n - 6);

                return (code1 + f1 + code1 + f2 + code2 + f3 + code3 + m + l1 + code2 + l2 + code3 + l3);
            }
            catch
            {
                return code1 + password + code3;
            }
        }

        // if (show)
        //     {
        //         var final = password;
        //         final = final.Replace(code1, "");
        //         final = final.Replace(code2, "");
        //         final = final.Replace(code3, "");
        //         return final;
        //     }         
    }

    public enum TokenProviderResolverResult
    {
        Success,
        WrongUsernameOrPassword,
        CannotSignin,
        LockedOut,
        NotActive,
        //OaSuccess,
        OaNotSuccess,
        EmailNotConfirmed
    }

    public class CheckUserResponse
    {
        public bool isValid { get; set; }
        public CheckUserInfo user { get; set; }
    }

    public class CheckUserInfo
    {
        public string userName { get; set; }
        public string fullName { get; set; }
        public string departmentCode { get; set; }
        public string departmentName { get; set; }
        public string sex { get; set; }
        public string phoneNumber { get; set; }

        public DateTime birthday { get; set; }

        public string companyCode { get; set; }
        public string updater { get; set; }
    }
}
