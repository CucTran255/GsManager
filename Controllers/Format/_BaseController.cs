using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.IO;
using Microsoft.Data.SqlClient;
using System.Linq.Expressions;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Net.Http;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api
{
    public partial class BaseController : Controller
    {
        private ApplicationUser _currentUser = null;
        private int _currentUserId = 0;
        private Dictionary<string, bool> _userCaps = new Dictionary<string, bool>();
        protected ApplicationDbContext db
        {
            get
            {
                return (ApplicationDbContext)HttpContext.RequestServices.GetService(typeof(ApplicationDbContext));
            }
        }

        protected string connectionString
        {
            get
            {
                return db.connectionString;
            }
        }

        protected SqlDataReader dbQuerySQL(string sql)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    return reader;
                    // while (reader.Read())
                    // {
                    //     Console.WriteLine(String.Format("{0}, {1}",
                    //     reader["HealthDate"], reader["UserName"]));// etc
                    // }
                }
                finally
                {
                    // Always call Close when done reading.
                    reader.Close();
                }
            }
        }

        //yyyy-MM-dd
        protected string FormatDate(string dateTime)
        {
            return String.Format("{0}-{1}-{2}", dateTime.Substring(0, 4), dateTime.Substring(4, 2), dateTime.Substring(6, 2));
        }

        protected UserManager<ApplicationUser> userManager
        {
            get
            {
                return (UserManager<ApplicationUser>)HttpContext.RequestServices.GetService(typeof(UserManager<ApplicationUser>));
            }
        }

        protected SignInManager<ApplicationUser> signInManager
        {
            get
            {
                return (SignInManager<ApplicationUser>)HttpContext.RequestServices.GetService(typeof(SignInManager<ApplicationUser>));
            }
        }


        protected IHostingEnvironment environment
        {
            get
            {
                return (IHostingEnvironment)HttpContext.RequestServices.GetService(typeof(IHostingEnvironment));
            }
        }

        protected CommonService autoCommonService
        {
            get
            {
                return (CommonService)HttpContext.RequestServices.GetService(typeof(CommonService));
            }
        }

        protected FirebaseService firebaseService
        {
            get
            {
                return (FirebaseService)HttpContext.RequestServices.GetService(typeof(FirebaseService));
            }
        }

        protected FhsNoteService fhsNoteService
        {
            get
            {
                return (FhsNoteService)HttpContext.RequestServices.GetService(typeof(FhsNoteService));
            }
        }

        protected OptionService options
        {
            get
            {
                return (OptionService)HttpContext.RequestServices.GetService(typeof(OptionService));
            }
        }

        protected UploadService uploadService
        {
            get
            {
                return (UploadService)HttpContext.RequestServices.GetService(typeof(UploadService));
            }
        }

        protected CommonService commonService
        {
            get
            {
                return (CommonService)HttpContext.RequestServices.GetService(typeof(CommonService));
            }
        }

        protected ConnectServerService connectServerService
        {
            get
            {
                return (ConnectServerService)HttpContext.RequestServices.GetService(typeof(ConnectServerService));
            }
        }

        protected MultiSiteAccessor multiSiteAccessor
        {
            get
            {
                return (MultiSiteAccessor)HttpContext.RequestServices.GetService(typeof(MultiSiteAccessor));
            }
        }

        protected int CurrentUserId
        {
            get
            {
                if (_currentUserId == 0)
                {
                    _currentUserId = GetCurrentUser().Result.Id;
                }
                return _currentUserId;
            }
        }

        protected bool IsAdmin
        {
            get
            {
                return User.IsInRole("Administrators");
            }
        }

        protected ApplicationUser CurrentUser
        {
            get
            {
                if (_currentUser == null)
                {
                    _currentUser = GetCurrentUser().Result;
                }
                return _currentUser;
            }
        }

        protected async Task<ApplicationUser> GetCurrentUser()
        {
            return await db.Users
                .Include(u => u.Roles)
                .Include(u => u.Claims)
                .FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
        }

        protected string CurrentUserName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(User.Identity.Name))
                {
                    throw new Exception();
                }
                return User.Identity.Name;
            }
        }

        protected string CurrentLanguage
        {
            get { return "vi"; }
        }

        protected DateTime CurrentDateTimeVN
        {
            get
            {
                var timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                return TimeZoneInfo.ConvertTime(DateTime.Now, timeZoneInfo);
            }
        }
        protected DateTime ConvertTimeVN(DateTime dateTime)
        {
            var timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            return TimeZoneInfo.ConvertTime(dateTime, timeZoneInfo);
        }

        //Convert 1 -> 01 (Time: Hour, minute)
        protected string ConvertTimeTwoNumber(int number)
        {
            return string.Format("{0}{1}", (number < 10) ? "0" : "", number);
        }

        protected object JsonDecode(string value)
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject(value);
        }

        protected TType JsonDecode<TType>(string value)
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject<TType>(value);
        }

        protected string JsonEncode(object value)
        {
            return Newtonsoft.Json.JsonConvert.SerializeObject(value);
        }

        #region Note
        protected async Task SendNoteAsync(string to, string subject, string content)
        {
            var html = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
            var data = new BodyFhsNote
            {
                To = to,
                Subject = subject,
                Content = html
            };
            await fhsNoteService.SendNoteAsync(data);
        }
        #endregion

        #region Notification

        /// <summary>
        /// Gửi thông báo, không bao gồm admin
        /// </summary>
        protected async Task SendNotificationAsync(string content, string link, IEnumerable<int> userIds)
        {
            await SendNotificationAsync(null, content, link, userIds);
        }

        /// <summary>
        /// Gửi thông báo, không bao gồm admin
        /// </summary>
        protected async Task SendNotificationAsync(string title, string content, string link, IEnumerable<int> userIds)
        {
            await firebaseService.CreateNotificationAsync(title, content, link, userIds, CurrentUserId);
        }

        /// <summary>
        /// Gửi thông báo, không bao gồm admin
        /// </summary>
        protected async Task SendNotificationAsync(string content, string link, Expression<Func<ApplicationUser, bool>> where)
        {
            await SendNotificationAsync(null, content, link, where, false);
        }

        /// <summary>
        /// Gửi thông báo, tùy chọn bao gồm admin
        /// </summary>
        protected async Task SendNotificationAsync(string title, string content, string link, Expression<Func<ApplicationUser, bool>> where, bool includeAdmin = false)
        {
            await SendNotificationAsync(title, content, link, where, includeAdmin, NotificationType.Normal, true);
        }

        /// <summary>
        /// Gửi thông báo, tùy ý
        /// </summary>
        protected async Task SendNotificationAsync(string title, string content, string link, Expression<Func<ApplicationUser, bool>> where, bool includeAdmin = false, NotificationType type = NotificationType.Normal, bool dontSendToCreator = true)
        {
            await SendNotificationAsync(title, content, link, where, includeAdmin, type, dontSendToCreator, CurrentUserId);
        }


        /// <summary>
        /// Gửi thông báo, tùy ý
        /// </summary>
        protected async Task SendNotificationAsync(string title, string content, string link, Expression<Func<ApplicationUser, bool>> where, bool includeAdmin = false, NotificationType type = NotificationType.Normal, bool dontSendToCreator = true, int? creatorId = null)
        {
            link = link?.ToLower();

            var uids = await db.Users.Where(where).Select(u => u.Id).Distinct().ToListAsync();
            if (includeAdmin)
            {
                var adminIds = await db.Roles.Where(r => r.Name == "Administrators").SelectMany(r => r.Users.Select(u => u.UserId)).Distinct().ToListAsync();
                uids = uids.Concat(adminIds).Distinct().ToList();
            }
            await firebaseService.CreateNotificationAsync(title, content, link, uids, creatorId ?? CurrentUserId, type, dontSendToCreator);
        }

        /// <summary>
        /// Gửi thông báo nhiều người, mỗi người 1 nội dung khác nhau
        /// </summary>
        /// <param name="notifies">[{ Body = "chào hoàng anh", UserName = "VNW0001" }]</param>
        /// <param name="maxConcurrency"> Mỗi bản tin gửi song song, tối đa maxConcurrency (50 mặc định).</param>
        /// <returns> giới hạn số tác vụ đồng thời (maxConcurrency)</returns>
        protected async Task SendNotificationMultiAsync(List<NotifyDto> notifies, int maxConcurrency = 50)
        {
            await firebaseService.PushMultipleNotificationsAsync(notifies, maxConcurrency);
        }
        #endregion

        protected bool UserHasCap(string cap, int? branchId = null)
        {
            if (User == null) return false;

            cap = commonService.UserHelper.GetFullCapName(cap);

            if (_userCaps.ContainsKey(cap))
            {
                return _userCaps[cap];
            }
            else
            {
                var allow = commonService.UserHelper.UserHasCap(CurrentUserId, cap);

                _userCaps.Add(cap, allow);
                return allow;
            }
        }
        protected bool UserHasCaps(string caps)
        {
            if (IsAdmin) return true;
            var Caps = caps.Split(',');
            foreach (var cap in caps)
            {
                if (!UserHasCap(cap.ToString()))
                {
                    return false;
                }
            }
            return false;
        }

        protected JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        };

        protected IActionResult ModelError(string error = null)
        {
            var list = ModelState.Values.SelectMany(v =>
               v.Errors.Select(e => !string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.ErrorMessage : (e.Exception != null ? e.Exception.Message : "Unknow error")));

            return BadRequest(new
            {
                error = error ?? "Lỗi",
                message = string.Join("\n", list)
            });
        }

        protected IActionResult IdentityError(IdentityResult result, string error = null)
        {
            var list = result.Errors.Select(e =>
            {
                if (e.Description.Contains("Passwords must be"))
                {
                    return "Mật khẩu cần tối thiểu 6 ký tự.";
                }
                // if (e.Description.Contains ("Email") && e.Description.Contains ("already taken")) {
                //     return "Email đã được sử dụng.";
                // }
                if (e.Description.Contains("User name") && e.Description.Contains("already taken"))
                {
                    return "Tên người dùng đã được sử dụng.";
                }
                if (e.Description.Contains("Incorrect password"))
                {
                    return "Mật khẩu không chính xác.";
                }
                if (e.Description.Contains("Invalid token"))
                {
                    return "Mã khôi phục không đúng hoặc hết hạn";
                }
                return e.Description;
            });

            return BadRequest(new
            {
                error = error ?? "Lỗi",
                message = string.Join("\n", list)
            });
        }

        protected IActionResult Error(string message = null, string error = null)
        {
            return BadRequest(new
            {
                error = error ?? "Lỗi",
                message = message
            });
        }

        protected IActionResult Error(object error)
        {
            return BadRequest(error);
        }

        protected IActionResult Success(string message = null)
        {
            return Ok(new
            {
                success = true,
                message = message ?? "Thành công"
            });
        }

        protected async Task AddLogRangeAsync(List<Log> logs)
        {
            await commonService.LogHelper.AddLogRangeAsync(logs);
        }

        protected async Task AddLogAsync(int objectId, LogObject objectType, LogType action, string content, bool isError = false)
        {
            if (User != null && User.Identity.IsAuthenticated)
            {
                await commonService.LogHelper.AddLogAsync(CurrentUserId, objectId, objectType, action, content, isError);
            }
        }

        protected async Task AddLogAsync(int objectId, string objectCode, LogObject objectType, LogType action, string content, bool isError = false)
        {
            if (User != null && User.Identity.IsAuthenticated)
            {
                await commonService.LogHelper.AddLogAsync(CurrentUserId, objectId, objectCode, objectType, action, content, isError);
            }
        }

        protected async Task AddLogAsync(int userId, int objectId, LogObject objectType, LogType action, string content, bool isError = false)
        {
            await commonService.LogHelper.AddLogAsync(userId, objectId, objectType, action, content, isError);
        }

        //Food
        protected async Task FoodAddLogAsync(string FoodOrderCode, string UserNameManager, string UserNameFood,
        string content, LogType logType, int? UserId = null)
        {
            if (!string.IsNullOrWhiteSpace(CurrentUserName) || User != null)
            {
                string code = DateTime.Now.ToString("yyyyMMdd-HHmm:ss.fff");
                await commonService.LogHelper.FoodAddLogAsync(new FoodLog
                {
                    Code = code,
                    FoodOrderCode = FoodOrderCode,
                    UserNameManager = UserNameManager,
                    UserNameFood = UserNameFood,
                    Content = content,
                    CreateDate = DateTime.Now,
                    LogType = logType,
                    UserId = UserId
                });
            }
        }

        protected bool CheckUserServer(string username, string password)
        {
            return connectServerService.CheckUser(username, password);
        }

        protected async Task<bool> CheckUserSSOAsync(string username, string password)
        {
            return await fhsNoteService.CheckUserAsync(username, password);
        }

        protected async Task<UserHuResModel> GetUserHRofSSOAsync()
        {
            //var user = db.Users.FirstOrDefault(t=>t.UserName == "VNW0018230");
            var token = await userManager.GeneratePasswordResetTokenAsync(CurrentUser);
            return await fhsNoteService.GetYourHRAsync(CurrentUserName, token);
        }

        protected async Task SendNotification(DateTime date, int? position = null, int? detail = null, decimal temperature = 0, bool delete = false)
        {
            try
            {
                if (User != null && User.Identity.IsAuthenticated)
                {
                    // var userName = CurrentUser.UserName;
                    // var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    var httpClient = new HttpClient();

                    var notificationService = new FhsNoteService(db, null, null);

                    string[] users = { "user1", "user2", "user3" };
                    string title = "FHS Notify";
                    string content = "This is a test notification.";

                    await notificationService.SendNotificationAsync(users, title, content);
                }
            }
            catch { }
        }

        //Chuyển tiếng việt có dấu và khoảng trắng thành không dấu và cách nhau bởi dấu -
        protected string ConvertToUnSignVietNam(string input)
        {
            // Normalize the input string to FormD, decomposing characters into base characters and diacritics
            // string normalizedString = input.Normalize(NormalizationForm.FormD);

            // // Use Regular Expressions to remove diacritics
            // string result = Regex.Replace(normalizedString, @"\p{Mn}", "");

            // // Replace spaces with dashes
            // result = result.Replace(' ', '-');

            return input;
        }

    }
}