// using Microsoft.AspNetCore.Hosting;
// using Microsoft.AspNetCore.Http;
// using System.Net;
// using Microsoft.Extensions.Configuration;
// using Newtonsoft.Json;
// using Newtonsoft.Json.Serialization;
// using System;
// using System.Collections.Generic;
// using System.IO;
// using System.Linq;
// using System.Text;
// using System.Threading.Tasks;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Options;
// using GsHoangAnh.Site;
// using GsHoangAnh.Api.Data;
// using GsHoangAnh.Api.Models;
// using System.Net.Http;
// //using Google.Apis.Auth.OAuth2;
// using System.Web;
// using Microsoft.Data.SqlClient;
// using System.Data;
// using System.Threading;
// using GsHoangAnh.Api.RequestBody;

// namespace GsHoangAnh.Api.Services
// {
//     public class FirebaseService
//     {
//         ApplicationDbContext db;
//         FirebaseConfig config = new FirebaseConfig();

//         public List<string> _admins = new List<string> { "VNW0001248", "VNW0005272", "VNW0000014" };


//         string host;
//         // private static readonly HttpClient httpClient = new HttpClient
//         // {
//         //     Timeout = TimeSpan.FromSeconds(70) // Timeout 30s
//         // };

//         private readonly HttpClient _client;

//         public FirebaseService(
//             ApplicationDbContext db,
//             IOptionsSnapshot<AppSettings> appSettings,
//             IHttpContextAccessor httpcontextAcc,
//             IHttpClientFactory httpClientFactory   // <-- thêm
//         )
//         {
//             this.db = db;
//             this.config = appSettings.Value.FirebaseConfig;
//             this.host = httpcontextAcc.HttpContext != null ? httpcontextAcc.HttpContext.Request.Host.Host : "unknow";
//             _client = httpClientFactory.CreateClient("FcmRelay");
//             _client.Timeout = TimeSpan.FromSeconds(60); // timeout hợp lý
//         }


//         public async Task CreateNotificationAsync(string title, string content, string link, IEnumerable<int> userIds, int creatorId, NotificationType type = NotificationType.Normal, bool dontSendToCreator = true)
//         {
//             if (userIds == null)
//             {
//                 return;
//             }

//             if (dontSendToCreator)
//             {
//                 userIds = userIds.Where(id => id != creatorId);
//             }

//             var creator = await db.Users.Where(u => u.Id == creatorId).Select(u => new
//             {
//                 Id = u.Id,
//                 UserName = u.UserName,
//                 Avatar = u.Avatar,
//                 FullName = u.FullName,
//                 Email = u.Email
//             }).FirstOrDefaultAsync();


//             if (creator == null)
//             {
//                 creator = await db.Users.Select(u => new
//                 {
//                     Id = u.Id,
//                     UserName = u.UserName,
//                     Avatar = u.Avatar,
//                     FullName = u.FullName,
//                     Email = u.Email
//                 }).FirstOrDefaultAsync();
//             }

//             if (title == null)
//             {
//                 title = creator.FullName;
//             }

//             var notif = new Notification();

//             notif.UserId = creator.Id;
//             notif.CreateDate = DateTime.Now;
//             notif.Content = content;
//             notif.Link = link;
//             notif.Type = type;

//             notif.Users = userIds.Distinct().Select(id => new NotificationUser
//             {
//                 UserId = id,
//                 Status = NotificationStatus.New
//             }).ToList();

//             try
//             {
//                 db.Notifications.Add(notif);
//                 await db.SaveChangesAsync();
//             }
//             catch (Exception ex)
//             {

//             }

//             var newCountList = await db.Users.Where(u => userIds.Contains(u.Id)).Select(u => new
//             {
//                 UserId = u.Id,
//                 Count = u.Notifications.Count(n => n.Status == NotificationStatus.New)
//             }).ToListAsync();

//             // send v1
//             //var devices = await db.Devices.Where(d => userIds.Contains(d.UserId)).ToListAsync();
//             var devicesRaw = await db.Devices
//                     .Where(d => userIds.Contains(d.UserId))
//                     .OrderByDescending(d => d.LastConnection)
//                     .ToListAsync();

//             var devices = devicesRaw
//                 .GroupBy(d => d.UserId)
//                 .Select(g => g.First())
//                 .ToList();



//             foreach (var item in newCountList)
//             {
//                 var itemDevices = devices.Where(d => item.UserId == d.UserId).ToList();
//                 await PushNotificationV1Async(itemDevices, new HttpV1Body
//                 {
//                     id = notif.Id.ToString(),
//                     link = notif.Link,
//                     image = creator.Avatar,
//                     title = title,
//                     body = notif.Content,
//                     date = notif.CreateDate.ToString(),
//                     username = creator.UserName,
//                     badge = item.Count.ToString()
//                 });
//             }
//         }

//         public async Task PushNotificationAsync(IEnumerable<int> userIds, ClientNotification rowData)
//         {
//             await PushNotificationAsync(userIds, (object)rowData);
//         }

//         public async Task PushNotificationAsync(IEnumerable<int> userIds, object rowData)
//         {
//             if (userIds == null) return;

//             // var devices = await db.Devices.Where(d => userIds.Contains(d.UserId)).ToListAsync();
//             var devicesRaw = await db.Devices
//                 .Where(d => userIds.Contains(d.UserId))
//                 .OrderByDescending(d => d.LastConnection)
//                 .ToListAsync();

//             var devices = devicesRaw
//                 .GroupBy(d => d.UserId)
//                 .Select(g => g.First())
//                 .ToList();



//             await PushNotificationAsync(devices, rowData);
//         }

//         public async Task PushNotificationAsync(IEnumerable<int> userIds, string title, string body, object rowData)
//         {
//             if (userIds == null) return;

//             //var devices = await db.Devices.Where(d => userIds.Contains(d.UserId)).ToListAsync();
//             var devicesRaw = await db.Devices
//                 .Where(d => userIds.Contains(d.UserId))
//                 .OrderByDescending(d => d.LastConnection)
//                 .ToListAsync();

//             var devices = devicesRaw
//                 .GroupBy(d => d.UserId)
//                 .Select(g => g.First())
//                 .ToList();



//             await PushNotificationAsync(devices, title, body, rowData);
//         }

//         public async Task PushNotificationAsync(List<Device> devices, ClientNotification rowData)
//         {
//             await PushNotificationAsync(devices, rowData.Title, rowData.Content, rowData);
//         }

//         public async Task PushNotificationAsync(List<Device> devices, string title, string body, object rowData)
//         {
//             List<string> expIds = devices.Where(item => item.IsExpoToken).Select(item => item.Token).Distinct().ToList();

//             List<string> deviceWebIds = devices.Where(item => item.Type == DeviceType.WebBrowser).Select(item => item.Token).Distinct().ToList();

//             // List<string> deviceIosIds = query
//             //     .Where(item => !item.Token.StartsWith("ExponentPushToken") && item.DeviceBrand == "Apple" && item.DeviceModel != "Browser")
//             //     .Select(item => item.Token).Distinct().ToList();

//             // List<string> deviceAndroidIds = query
//             //     .Where(item => !item.Token.StartsWith("ExponentPushToken") && item.DeviceBrand != "Apple" && item.DeviceModel != "Browser")
//             //     .Select(item => item.Token).Distinct().ToList();

//             if (expIds.Any())
//             {
//                 var payload = expIds.Select(id => new
//                 {
//                     to = id,
//                     title = title,
//                     body = body,
//                     data = rowData
//                 });

//                 await ExpoSendAsync(payload);
//             }

//             if (deviceWebIds.Any())
//             {
//                 var dataWeb = new
//                 {
//                     collapse_key = "ecrm-web",
//                     data = rowData,
//                     delay_while_idle = true,
//                     registration_ids = deviceWebIds.ToArray()
//                 };
//                 await FcmSendAsync(dataWeb);
//             }

//             /*
//             if (deviceIosIds.Any())
//             {
//                 var dataIos = new
//                 {
//                     collapse_key = "ecrm-ios",
//                     time_to_live = 864000, //10 days
//                     content_available = true,
//                     notification = new
//                     {
//                         id = notif.Id,
//                         color = "#66BB6A",
//                         title = notif.UserDisplayName,
//                         body = notif.Content,
//                         icon = "ic_notification",
//                         priority = "high",
//                         show_in_foreground = true,
//                         badge = notif.Badge,
//                         sound = "default",
//                         click_action = "fcm.ACTION.HELLO",
//                     },
//                     show_in_foreground = true,
//                     priority = "high",
//                     data = notif,
//                     registration_ids = deviceIosIds.ToArray()
//                 };
//                 FcmSend(dataIos);
//             }

//             if (deviceAndroidIds.Any())
//             {
//                 var dataAndroid = new
//                 {
//                     collapse_key = "ecrm-android",
//                     time_to_live = 864000, //10 days
//                     data = new
//                     {
//                         Id = notif.Id,
//                         ActionLink = notif.ActionLink,
//                         Badge = notif.Badge,
//                         Content = notif.Content,
//                         DisplayDate = notif.DisplayDate,
//                         UserAvatar = notif.UserAvatar,
//                         UserDisplayName = notif.UserDisplayName,
//                         UserProfileLink = notif.UserProfileLink,

//                         custom_notification = new
//                         {
//                             id = notif.Id,
//                             color = "#66BB6A",
//                             title = notif.UserDisplayName,
//                             body = notif.Content,
//                             icon = "ic_notification",
//                             priority = "high",
//                             badge = notif.Badge,
//                             sound = "default",
//                             click_action = "fcm.ACTION.HELLO",
//                         }
//                     },
//                     priority = "high",
//                     registration_ids = deviceAndroidIds.ToArray()
//                 };
//                 FcmSend(dataAndroid);
//             }
//             */
//         }

//         public async Task PushNotificationAsync(List<Device> devices, object rowData)
//         {
//             List<string> expIds = devices.Where(item => item.IsExpoToken).Select(item => item.Token).Distinct().ToList();

//             List<string> deviceWebIds = devices.Where(item => item.Type == DeviceType.WebBrowser).Select(item => item.Token).Distinct().ToList();

//             if (expIds.Any())
//             {
//                 var payload = expIds.Select(id => new
//                 {
//                     to = id,
//                     data = rowData
//                 });

//                 await ExpoSendAsync(payload);
//             }

//             if (deviceWebIds.Any())
//             {
//                 var dataWeb = new
//                 {
//                     collapse_key = "gs-web",
//                     data = rowData,
//                     delay_while_idle = true,
//                     registration_ids = deviceWebIds.ToArray()
//                 };
//                 await FcmSendAsync(dataWeb);
//             }
//         }

//         private async Task FcmSendAsync(object data)
//         {
//             if (config == null || config.ApiKey == null || config.SenderId == null)
//             {
//                 return;
//             }
//             try
//             {
//                 using (WebClient client = new WebClient())
//                 {
//                     client.Headers.Add(string.Format("Authorization: key={0}", config.ApiKey));
//                     client.Headers.Add(string.Format("Sender: id={0}", config.SenderId));
//                     var res = await client.UploadAsJsonAsync("https://fcm.googleapis.com/fcm/send", data);
//                 }
//             }
//             catch
//             {
//             }
//         }


//         private async Task ExpoSendAsync(object data)
//         {
//             try
//             {
//                 using (WebClient client = new WebClient())
//                 {
//                     var res = await client.UploadAsJsonAsync("https://exp.host/--/api/v2/push/send", data);
//                 }
//             }
//             catch
//             {
//             }
//         }

//         public async Task PushNotificationV1Async(IEnumerable<int> userIds, HttpV1Body body)
//         {
//             if (userIds == null) return;

//             //var devices = await db.Devices.Where(d => userIds.Contains(d.UserId)).ToListAsync();
//             var devicesRaw = await db.Devices
//                 .Where(d => userIds.Contains(d.UserId))
//                 .OrderByDescending(d => d.LastConnection)
//                 .ToListAsync();

//             var devices = devicesRaw
//                 .GroupBy(d => d.UserId)
//                 .Select(g => g.First())
//                 .ToList();




//             await PushNotificationV1Async(devices, body);
//         }

//         public Task PushNotificationV1Async(List<Device> devices, HttpV1Body data)
//         {
//             var tokens = devices
//                 .Where(d => (d.Type == DeviceType.Android || d.Type == DeviceType.Ios)
//                             && !string.IsNullOrWhiteSpace(d.Token))
//                 .Select(d => d.Token)
//                 .Distinct()
//                 .ToList();

//             const int batchSize = 50;
//             const int maxConcurrency = 8;
//             var semaphore = new SemaphoreSlim(maxConcurrency);

//             async Task SendOne(string token)
//             {
//                 await semaphore.WaitAsync().ConfigureAwait(false);
//                 try
//                 {
//                     var formBody = new Dictionary<string, string>
//                     {
//                         ["title"] = data.title ?? "FHS",
//                         ["body"] = data.body ?? "",
//                         ["token"] = token,
//                         ["badge"] = data.badge ?? "0",
//                         ["link"] = data.link ?? "",
//                         ["other"] = data.link ?? "",
//                         ["tag"] = Guid.NewGuid().ToString(),
//                          ["sound"] = "default" 
//                     };

//                     await FcmSendV2Async(formBody).ConfigureAwait(false);
//                 }
//                 finally
//                 {
//                     semaphore.Release();
//                 }
//             }

//             return Task.Run(async () =>
//             {
//                 for (int i = 0; i < tokens.Count; i += batchSize)
//                 {
//                     var batch = tokens.Skip(i).Take(batchSize).Select(SendOne).ToList();
//                     await Task.WhenAll(batch).ConfigureAwait(false);

//                     if (i + batchSize < tokens.Count)
//                         await Task.Delay(1000).ConfigureAwait(false); // nghỉ 1s giữa các batch
//                 }
//             });
//         }

//         private Task FcmSendV1Async(IEnumerable<KeyValuePair<string, string>> dataKvp)
//         {
//             var dict = dataKvp.ToDictionary(kv => kv.Key, kv => kv.Value);
//             return FcmSendV2Async(dict);
//         }


//         //     public void getAccessToken()
//         //     {
//         //         string bearer;
//         //         GoogleCredential credential;

//         //         //string fichero = Microsoft.Extensions.Hosting.MapPath("") + "//service-account.json";
//         //         var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "service-account.json");

//         //         using (Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
//         //         {
//         //             credential = GoogleCredential.FromStream(stream);
//         //         }
//         //         credential = credential.CreateScoped(new[] {
//         //    "https://www.googleapis.com/auth/analytics.readonly" });


//         //         try
//         //         {
//         //             Task<string> task = ((ITokenAccess)credential).GetAccessTokenForRequestAsync();
//         //             task.Wait();
//         //             bearer = task.Result;

//         //         }
//         //         catch (AggregateException ex)
//         //         {
//         //             throw ex.InnerException;
//         //         }
//         //     }

//         #region NOTIFY:gửi nhiều nội dung cho username tương ứng
//         public async Task PushMultipleNotificationsAsync(List<NotifyDto> notifies, int maxConcurrency = 50)
//         {
//             if (notifies == null || !notifies.Any()) return;

//             const int batchSize = 100;
//             int totalBatches = (int)Math.Ceiling((double)notifies.Count / batchSize);

//             for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
//             {
//                 var currentBatch = notifies.Skip(batchIndex * batchSize).Take(batchSize).ToList();

//                 // Lấy danh sách userName → userId
//                 var userNames = currentBatch.Select(n => n.UserName).Distinct().ToList();

//                 var users = await db.Users
//                     .Where(u => userNames.Contains(u.UserName))
//                     .Select(u => new { u.Id, u.UserName })
//                     .ToListAsync();

//                 var userMap = users.ToDictionary(u => u.UserName, u => u.Id);
//                 var userIds = users.Select(u => u.Id).ToList();

//                 var devicesRaw = await db.Devices
//                     .Where(d => userIds.Contains(d.UserId))
//                     .ToListAsync();

//                 var devices = devicesRaw
//                     .GroupBy(d => d.UserId)
//                     .Select(g => g.OrderByDescending(d => d.LastConnection).First())
//                     .ToList();

//                 var deviceMap = devices
//                     .GroupBy(d => d.UserId)
//                     .ToDictionary(g => g.Key, g => g.ToList());

//                 var notifyTasks = new List<Task>();
//                 using var semaphore = new SemaphoreSlim(maxConcurrency);

//                 foreach (var notify in currentBatch)
//                 {
//                     if (!userMap.TryGetValue(notify.UserName, out int userId)) continue;
//                     if (!deviceMap.TryGetValue(userId, out var userDevices)) continue;

//                     var context = new NotifyRetryContext
//                     {
//                         Notify = notify,
//                         Devices = userDevices
//                     };

//                     var task = Task.Run(async () =>
//                             {
//                                 await semaphore.WaitAsync();
//                                 try
//                                 {
//                                     await SendNotificationWithRetryAsync(context);
//                                 }
//                                 finally
//                                 {
//                                     semaphore.Release();
//                                 }
//                             });


//                     notifyTasks.Add(task);
//                 }

//                 await Task.WhenAll(notifyTasks);
//             }
//         }

//         private async Task SendNotificationWithRetryAsync(NotifyRetryContext context, int maxRetry = 3, string link = "notify")
//         {
//             var data = new HttpV1Body
//             {
//                 title = "FHS",
//                 body = context.Notify.Body,
//                 badge = "2",
//                 link = link
//             };

//             while (context.RetryCount < maxRetry)
//             {
//                 try
//                 {
//                     await PushNotificationV2Async(context.Devices, data);
//                     return; // Thành công → thoát
//                 }
//                 catch (HttpRequestException)
//                 {
//                     context.RetryCount++;
//                     await Task.Delay(1000); // Chờ 1s rồi thử lại
//                 }
//                 catch (Exception ex)
//                 {
//                     Console.WriteLine($"Lỗi không mong muốn khi gửi tới {context.Notify.UserName}: {ex.Message}");
//                     return;
//                 }
//             }

//             Console.WriteLine($"Gửi thất bại sau {maxRetry} lần: {context.Notify.UserName}");
//         }


//         public Task PushNotificationV2Async(List<Device> devices, HttpV1Body data)
//         {
//             var tokens = devices
//                 .Where(d => (d.Type == DeviceType.Android || d.Type == DeviceType.Ios)
//                             && !string.IsNullOrWhiteSpace(d.Token))
//                 .Select(d => d.Token)
//                 .Distinct()
//                 .ToList();

//             const int batchSize = 50;
//             const int maxConcurrency = 8;
//             var semaphore = new SemaphoreSlim(maxConcurrency);

//             async Task SendOne(string token)
//             {
//                 await semaphore.WaitAsync().ConfigureAwait(false);
//                 try
//                 {
//                     var formBody = new Dictionary<string, string>
//                     {
//                         ["title"] = data.title ?? "FHS",
//                         ["body"] = data.body ?? "",
//                         ["token"] = token,
//                         ["badge"] = data.badge ?? "0",
//                         ["link"] = data.link ?? "",
//                         ["other"] = data.link ?? "",
//                         ["tag"] = Guid.NewGuid().ToString(),
//                          ["sound"] = "default" 
//                     };

//                     await FcmSendV2Async(formBody).ConfigureAwait(false);
//                 }
//                 finally
//                 {
//                     semaphore.Release();
//                 }
//             }

//             return Task.Run(async () =>
//             {
//                 for (int i = 0; i < tokens.Count; i += batchSize)
//                 {
//                     var batch = tokens.Skip(i).Take(batchSize).Select(SendOne).ToList();
//                     await Task.WhenAll(batch).ConfigureAwait(false);

//                     if (i + batchSize < tokens.Count)
//                         await Task.Delay(1000).ConfigureAwait(false);
//                 }
//             });
//         }

//         private async Task FcmSendV2Async(Dictionary<string, string> data)
//         {
//             if (config == null || config.ApiKey == null || config.SenderId == null)
//                 return;

//             // Exponential backoff: 200ms, 400ms, 800ms, 1600ms, 3200ms
//             int[] backoffs = { 200, 400, 800, 1600, 3200 };

//             for (int attempt = 0; attempt < backoffs.Length; attempt++)
//             {
//                 try
//                 {
//                     using (var content = new FormUrlEncodedContent(data)) // TỰ set Content-Type
//                     {
//                         var response = await _client.PostAsync("https://fhs-vn.web.app/api/send", content)
//                                                     .ConfigureAwait(false);
//                         var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

//                         // Retry khi quá tải/tạm thời
//                         int code = (int)response.StatusCode;
//                         if (code == 429 || code == 408 || code >= 500)
//                         {
//                             await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
//                             continue;
//                         }

//                         if (!response.IsSuccessStatusCode)
//                             Console.WriteLine($"❌ FCM {response.StatusCode}: {body}");

//                         return; // xong (thành công hoặc lỗi không retry)
//                     }
//                 }
//                 catch (TaskCanceledException)
//                 {
//                     // timeout
//                     Console.WriteLine("⚠️ FCM timeout, retry...");
//                     await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
//                 }
//                 catch (HttpRequestException ex)
//                 {
//                     // lỗi mạng
//                     Console.WriteLine($"⚠️ HttpRequestException: {ex.Message}, retry...");
//                     await Task.Delay(backoffs[attempt]).ConfigureAwait(false);
//                 }
//             }
//         }



//         #endregion

//         public async Task NotifyAuto()
//         {
//             try
//             {
//                 await CheckManagerSendDepartment();
//                 await CheckSendNoteReceives();
//                 //IncidentRpChecks
//                 await CheckIncidentRpChecks();
//             }
//             catch
//             {

//             }
//         }



//         protected async Task CheckManagerSendDepartment()
//         {
//             var sends = new List<string>();
//             var sendSupervisors = db.ManagerSends.Where(t => t.Status == ManagerStatus.WaitSign || t.Status == ManagerStatus.Pending).Select(t => t.Supervisor).Distinct().ToList();
//             if (sendSupervisors.Any()) sends.AddRange(sendSupervisors);
//             var sendCreators = db.ManagerSends.Where(t => t.Status == ManagerStatus.Censorship).Select(t => t.Creator).Distinct().ToList();
//             if (sendCreators.Any()) sends.AddRange(sendCreators);
//             try
//             {
//                 if (sends.Any())
//                 {
//                     // //send notification
//                     // await CreateNotificationAsync("FHS Express",
//                     //                             "部分郵件寄件作業申請需要您確認，請造訪FHS-VN查看詳細資訊。",
//                     //                             "send/x",
//                     //                             notifyUsers.Select(t => t.Id).Distinct().ToArray(), 0);

//                     //send Note
//                     string to = string.Join(",", sends.Select(t => t + "@vnfpg"));
//                     string content = "請您點下列連結進入系統以處理您的待辦事項<br/><a href='https://www.fhs.com.tw/fhs_vn/manager-send' target='_blank'>https://www.fhs.com.tw/fhs_vn/manager-send</a>";

//                     var html = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
//                     var data = new BodyFhsNote
//                     {
//                         To = to,
//                         Subject = "請處理您的待辦事項（FHSVN-郵件寄件作業）",
//                         Content = html
//                     };
//                     FhsNoteService fhsNoteService = new FhsNoteService(db, null, null);
//                     await fhsNoteService.SendNoteAsync(data);
//                 }
//             }
//             catch (Exception e)
//             {

//             }
//             // var send1s = sendQuery.Select(t => t.Supervisor).Distinct().ToList();
//             // if (send1s.Any()) sends.AddRange(send1s);
//             // if (sends.Any())
//             // {
//             //     try
//             //     {
//             //         var notifyUsers = db.Users.Where(t => sends.Contains(t.UserName));
//             //         if (notifyUsers.Any())
//             //         {
//             //             // //send notification
//             //             // await CreateNotificationAsync("FHS Express",
//             //             //                             "部分郵件寄件作業申請需要您確認，請造訪FHS-VN查看詳細資訊。",
//             //             //                             "send/x",
//             //             //                             notifyUsers.Select(t => t.Id).Distinct().ToArray(), 0);

//             //             //send Note
//             //             string to = string.Join(",", notifyUsers.Select(t => t.UserName + "@vnfpg"));
//             //             string content = "請點下列連結進入電子表單系統查詢該單詳細資訊並核簽，謝謝<br/><a href='https://www.fhs.com.tw/fhs_vn/manager-send' target='_blank'>https://www.fhs.com.tw/fhs_vn/manager-send</a>";

//             //             var html = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
//             //             var data = new BodyFhsNote
//             //             {
//             //                 To = to,
//             //                 Subject = "FHS Express （提醒）",
//             //                 Content = html
//             //             };
//             //             FhsNoteService fhsNoteService = new FhsNoteService(db, null, null);
//             //             await fhsNoteService.SendNoteAsync(data);
//             //         }
//             //     }
//             //     catch (Exception e)
//             //     {

//             //     }
//             // }
//         }

//         /// <summary>
//         /// gửi cảnh báo xác nhận tới người nhận văn kiện (gửi tới NOTEs)
//         /// </summary>
//         /// <returns></returns>
//         protected async Task CheckSendNoteReceives()
//         {
//             var sends = new List<string>();
//             var sendSupervisors = db.ManagerReceives.Where(t => t.Status == ExpressStatus.Pending || t.Status == ExpressStatus.Confirmed).Select(t => t.Receiver).Distinct().ToList();
//             if (sendSupervisors.Any()) sends.AddRange(sendSupervisors);
//             // var sendCreators = db.ManagerSends.Where(t => t.Status == ManagerStatus.Censorship).Select(t => t.Creator).Distinct().ToList();
//             // if (sendCreators.Any()) sends.AddRange(sendCreators);
//             try
//             {
//                 if (sends.Any())
//                 {
//                     //send Note
//                     string to = string.Join(",", sends.Select(t => t + "@vnfpg"));
//                     string content = "CẢNH BÁO: Xin hãy truy cập FHS-VN để xác nhận bưu kiện nhận của bạn. <br/>Nếu quá hạn bạn vẫn không xác nhận, chúng tôi sẽ tổng hợp gửi về bộ phận của bạn!";

//                     var html = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
//                     var data = new BodyFhsNote
//                     {
//                         To = to,
//                         Subject = "請處理您的待辦車項（FHSVN-郵件收件作業）",
//                         Content = html
//                     };
//                     FhsNoteService fhsNoteService = new FhsNoteService(db, null, null);
//                     await fhsNoteService.SendNoteAsync(data);
//                 }
//             }
//             catch (Exception e)
//             {

//             }
//         }

//         protected async Task CheckIncidentRpChecks()
//         {
//             var sends = db.IncidentRpChecks.Where(t => t.Status == IncidentStatus.Pending);
//             try
//             {
//                 if (sends.Any())
//                 {
//                     // //send notification
//                     // await CreateNotificationAsync("FHS Express",
//                     //                             "部分郵件寄件作業申請需要您確認，請造訪FHS-VN查看詳細資訊。",
//                     //                             "send/x",
//                     //                             notifyUsers.Select(t => t.Id).Distinct().ToArray(), 0);

//                     //send Note
//                     string to = string.Join(",", sends.Select(t => t.Checker).Distinct().ToList().Select(t => t + "@vnfpg"));
//                     string content = "您在<b>FHS-VN</b>应用程序上有一个報案單需要确认，<br/>请尽快登录APP检查该单据，然后点击核准按钮进行确认。<br/>谢谢！";

//                     var html = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
//                     var data = new BodyFhsNote
//                     {
//                         To = to,
//                         Subject = "FHSVN-報案單",
//                         Content = html
//                     };
//                     FhsNoteService fhsNoteService = new FhsNoteService(db, null, null);
//                     await fhsNoteService.SendNoteAsync(data);

//                     //Thông báo cho trưởng phòng/phó phòng (cứ cách nhau 3 ngày)
//                     try
//                     {
//                         // Ngày hiện tại
//                         DateTime today = DateTime.Now;
//                         // Lọc danh sách thỏa mãn điều kiện cách ngày hôm nay đúng bội số của 3
//                         var filteredSends = sends
//                             .Where(s => (today - s.DateOfForm).TotalDays >= 0
//                             && (today - s.DateOfForm).TotalDays % 3 == 0)
//                             .ToList();
//                         if (filteredSends.Any())
//                         {
//                             var users = FormatNotifyNoteIncident(filteredSends.Select(t => t.Checker).Distinct().ToList());
//                             if (users.Any())
//                                 foreach (var user in users)
//                                 {
//                                     string toNotes = "";
//                                     if (!string.IsNullOrWhiteSpace(user.Manager))
//                                         toNotes = string.Join(",", user.Manager.Split(';').Select(u => u + "@vnfpg"));
//                                     if (!string.IsNullOrWhiteSpace(user.ManagerSenior))
//                                         toNotes = (!string.IsNullOrWhiteSpace(toNotes)) ? toNotes + "," + string.Join(",", user.ManagerSenior.Split(';').Select(u => u + "@vnfpg"))
//                                         : string.Join(",", user.ManagerSenior.Split(';').Select(u => u + "@vnfpg"));
//                                     if (!string.IsNullOrWhiteSpace(toNotes))
//                                     {
//                                         string content1 = string.Format("FHS-VN系統警告，員工{0}在APP上有未處理的報案單。請及時登入FHS-VN APP處理。<br/>如需協助，請聯繫：1504（Hoang Anh）。<br/>谢谢！", user.UserName);

//                                         var html1 = string.Format("<html style='width:100%; height:100%; margin: 0; padding: 0;'><body style='overflow:hidden; width:100%; height:100%; margin:0; padding:0;''>{0}</body></html>", content);
//                                         var data1 = new BodyFhsNote
//                                         {
//                                             To = toNotes,
//                                             Subject = "FHSVN-報案單",
//                                             Content = html1
//                                         };
//                                         FhsNoteService fhsNoteService1 = new FhsNoteService(db, null, null);
//                                         await fhsNoteService1.SendNoteAsync(data1);
//                                         // Đặt độ trễ giữa các lần gửi
//                                         await Task.Delay(3000); // Độ trễ 3 giây
//                                     }
//                                 }
//                         }
//                     }
//                     catch { }
//                 }
//             }
//             catch (Exception e)
//             {

//             }

//         }

//         public async Task NotifyPhoneAuto()
//         {
//             try
//             {
//                 await AutoSendNotifyPhoneIncidentEveryTwoHour();
//             }
//             catch
//             {

//             }
//         }

//         protected async Task AutoSendNotifyPhoneIncidentEveryTwoHour()
//         {
//             var sends = db.IncidentRpChecks.Where(t => t.Status == IncidentStatus.Pending).Select(t => t.Checker).Distinct().ToList();
//             if (sends.Any())
//             {
//                 var notifyUsers = db.Users.Where(t => sends.Contains(t.UserName));
//                 await CreateNotificationAsync("報案單",
//                         string.Format("你有一張報案單需要立即處理"),
//                         string.Format("incident"),
//                         notifyUsers.Select(t => t.Id).Distinct().ToArray(), 0);
//             }
//         }

//         public IEnumerable<NotifyNoteIncidentBody> FormatNotifyNoteIncident(List<string> userNames)
//         {
//             string strUserNames = string.Join(",", userNames);

//             string sql = @"
//                 WITH FilteredUsers AS (
//                 SELECT *
//                 FROM Users
//                 WHERE ',' + @userNames + ',' LIKE '%,' + UserName + ',%'
//                 )
//                 SELECT 
//                     U.UserName, 
//                     U.DepartmentCode, 
//                     D.Code, 
//                     D.ManagerSeniors, 
//                     D.Managers
//                 FROM 
//                     FilteredUsers U
//                 JOIN 
//                     DepartFormosa D
//                 ON 
//                     LEFT(U.DepartmentCode, 2) = LEFT(D.Code, 2)
//                 WHERE 
//                     NOT (D.ManagerSeniors IS NULL AND D.Managers IS NULL);";

//             var dt = new DataTable();
//             using (SqlConnection connection = new SqlConnection(db.connectionString))
//             {
//                 SqlCommand command = new SqlCommand(sql, connection);
//                 // ✅ phải truyền chuỗi đã join
//                 command.Parameters.AddWithValue("@userNames", strUserNames);

//                 // ✅ tăng timeout cho lệnh này
//                 command.CommandTimeout = 60; // hoặc 120
//                 connection.Open();

//                 SqlDataReader reader = command.ExecuteReader();
//                 try
//                 {
//                     dt.Load(reader);
//                     return dt.Rows.OfType<DataRow>().Select(dr => new NotifyNoteIncidentBody
//                     {
//                         UserName = dr.Field<string>("UserName"),
//                         Manager = dr.Field<string>("Manager"),
//                         ManagerSenior = dr.Field<string>("ManagerSenior")
//                     });
//                 }
//                 finally
//                 {
//                     reader.Close();
//                 }


//             }

//         }

//         public async Task NotifyTest(string userName = "")
//         {
//             HashSet<string> memberSet = new HashSet<string>(); // ✅ khởi tạo

//             memberSet.Add("VNW0014502");

//             if (!string.IsNullOrWhiteSpace(userName))
//             {
//                 memberSet.Add(userName);
//             }

//             //await SendBulkNotificationAsync(memberSet.ToList(), "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。");
//             await SendBulkNotificationV2Async(memberSet.ToList(), "FHS", "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。");
//         }


//         public async Task NotifyAndNote10EduXX()
//         {
//             try
//             {
//                 var today = DateTime.Now.Date;

//                 // 1) Lấy danh sách form trong 8 ngày gần đây hoặc chưa có Members
//                 var forms = await db.HrEdu10s
//                     .AsNoTracking()
//                     .Where(t => string.IsNullOrWhiteSpace(t.Members) || t.CreateDate.Date >= today.AddDays(-8))
//                     .Select(t => new { t.Code, t.Members })
//                     .ToListAsync();

//                 if (!forms.Any())
//                     return;

//                 // 2) Gom tất cả prefix cần lọc + danh sách thành viên đã ký để loại trừ
//                 var dept3Prefixes = new HashSet<string>();
//                 var dept2Prefixes = new HashSet<string>();
//                 var excludeMembers = new HashSet<string>(); // toàn bộ Members đã ký (chuẩn hoá 10 ký tự)

//                 foreach (var f in forms)
//                 {
//                     // Members -> bỏ trống thì thôi, có thì tách & chuẩn hoá (10 ký tự)
//                     if (!string.IsNullOrWhiteSpace(f.Members))
//                     {
//                         foreach (var m in f.Members.Split(';', StringSplitOptions.RemoveEmptyEntries))
//                         {
//                             var u = m.Trim();
//                             if (u.Length >= 10) u = u.Substring(0, 10);
//                             if (!string.IsNullOrWhiteSpace(u)) excludeMembers.Add(u);
//                         }
//                     }

//                     // Code -> lấy phần sau dấu '-', sinh prefix 3 & 2 ký tự
//                     var parts = f.Code?.Split('-');
//                     if (parts != null && parts.Length >= 2)
//                     {
//                         var code = parts[1]?.Trim();
//                         if (!string.IsNullOrEmpty(code))
//                         {
//                             if (code.Length >= 3) dept3Prefixes.Add(code.Substring(0, 3));
//                             if (code.Length >= 2) dept2Prefixes.Add(code.Substring(0, 2) + "0");
//                         }
//                     }
//                 }

//                 if (dept3Prefixes.Count == 0 && dept2Prefixes.Count == 0)
//                     return;

//                 // 3) Lấy base users từ DB (phần DB xử lý được)
//                 var baseUsers = await db.Users
//                     .AsNoTracking()
//                     .Where(u =>
//                         u.Status == IdentityStatus.Active &&
//                         u.UserName.StartsWith("VNW") &&
//                         !_admins.Contains(u.UserName))
//                     .Select(u => new { u.UserName, u.DepartmentCode })
//                     .ToListAsync();

//                 // 4) Lọc theo prefix + loại trừ members đã ký (ở RAM, tránh EF translate lỗi)
//                 bool StartsWithAny(string s, HashSet<string> prefixes)
//                 {
//                     // tối ưu: duyệt thủ công thay vì Any LINQ
//                     if (string.IsNullOrEmpty(s) || prefixes == null || prefixes.Count == 0) return false;
//                     foreach (var p in prefixes)
//                     {
//                         if (!string.IsNullOrEmpty(p) && s.StartsWith(p)) return true;
//                     }
//                     return false;
//                 }

//                 var targetUsers = baseUsers
//                     .Where(u =>
//                         !string.IsNullOrEmpty(u.DepartmentCode) &&
//                        (StartsWithAny(u.DepartmentCode, dept3Prefixes) ||
//                         StartsWithAny(u.DepartmentCode, dept2Prefixes)) &&
//                         !excludeMembers.Contains(u.UserName))
//                     .Select(u => u.UserName)
//                     .Distinct()
//                     .ToList();

//                 if (targetUsers.Count == 0)
//                     return;

//                 // 5) Gửi theo batch, có delay ngẫu nhiên để nhẹ server
//                 var rnd = new Random();
//                 const int batchSize = 100;
//                 for (int i = 0; i < targetUsers.Count; i += batchSize)
//                 {
//                     var batch = targetUsers.Skip(i).Take(batchSize).ToList();

//                     try
//                     {
//                         await SendBulkNotificationV2Async(
//                             batch,
//                             "FHS",
//                             "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。"
//                         );
//                     }
//                     catch (Exception e)
//                     {
//                         Console.WriteLine("❌ Error FCM detail: " + e.Message);
//                     }

//                     if (i + batchSize < targetUsers.Count)
//                         await Task.Delay(rnd.Next(1000, 3000)); // 1–3s
//                 }
//             }
//             catch (Exception ex)
//             {
//                 Console.WriteLine("❌ Lỗi NotifyAndNote10Edu: " + ex.Message);
//             }
//         }

//         public async Task NotifyAndNote10Edu()
//         {
//             try
//             {
//                 var today = DateTime.Now.Date;

//                 // 1) Lấy danh sách form trong 8 ngày gần đây hoặc chưa có Members
//                 var forms = await db.HrEdu10s
//                     .AsNoTracking()
//                     .Where(t => string.IsNullOrWhiteSpace(t.Members) || t.CreateDate.Date >= today.AddDays(-8))
//                     .Select(t => new { t.Code, t.Members })
//                     .ToListAsync();

//                 if (!forms.Any())
//                     return;

//                 var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

//                 foreach (var f in forms)
//                 {
//                     // --- Lấy codePart & departCode như SignedOrUnsigned ---
//                     var parts = f.Code?.Split('-');
//                     if (parts == null || parts.Length < 2) continue;

//                     var codePart = parts[1]?.Trim();
//                     if (string.IsNullOrEmpty(codePart)) continue;

//                     var departCode = codePart + "0";
//                     if (string.Equals(departCode, "ALL0", StringComparison.OrdinalIgnoreCase))
//                     {
//                         // Form ALL0 thì bỏ qua (giống action của bạn trả về rỗng)
//                         continue;
//                     }

//                     // --- Members CHỈ của form này (chuẩn hoá 10 ký tự) ---
//                     var signedList = !string.IsNullOrWhiteSpace(f.Members)
//                         ? f.Members.Split(';', StringSplitOptions.RemoveEmptyEntries)
//                                    .Select(s => s.Trim())
//                                    .Where(s => !string.IsNullOrEmpty(s))
//                                    .Select(s => s.Length >= 10 ? s.Substring(0, 10) : s)
//                                    .Distinct(StringComparer.OrdinalIgnoreCase)
//                                    .ToList()
//                         : new List<string>();

//                     // --- Base query: giống action của bạn ---
//                     IQueryable<ApplicationUser> q = db.Users.AsNoTracking()
//                         .Where(u =>
//                             u.UserName.StartsWith("VNW") &&
//                             u.Status == IdentityStatus.Active &&
//                             !string.IsNullOrEmpty(u.DepartmentCode) &&
//                             !_admins.Contains(u.UserName) &&
//                             !signedList.Contains(u.UserName) // chỉ loại trừ user đã ký của CHÍNH form này
//                         );

//                     // --- Áp dụng lọc theo departCode như SignedOrUnsigned ---
//                     if (departCode.Length >= 3 && departCode[2] == '0')
//                     {
//                         var depPrefix2 = departCode.Substring(0, 2);
//                         q = q.Where(u => u.DepartmentCode.Substring(0, 2) == depPrefix2);
//                     }
//                     else
//                     {
//                         q = q.Where(u => u.DepartmentCode == departCode);
//                     }

//                     // Lấy UserName của form hiện tại và thêm vào tập hợp mục tiêu
//                     var userNames = await q.Select(u => u.UserName).ToListAsync();
//                     foreach (var u in userNames)
//                         targets.Add(u);
//                 }

//                 if (targets.Count == 0)
//                     return;
//                 // 2) Gửi theo batch, có delay ngẫu nhiên để nhẹ server/endpoint
//                 var list = targets.ToList();
//                 var rnd = new Random();
//                 const int batchSize = 100;

//                 for (int i = 0; i < list.Count; i += batchSize)
//                 {
//                     var batch = list.Skip(i).Take(batchSize).ToList();
//                     try
//                     {
//                         await SendBulkNotificationV2Async(
//                             batch,
//                             "FHS",
//                             "Chưa ký đơn đào tạo 10 phút. 你有一張10分鐘教育訓練的單據還沒簽名。"
//                         );
//                     }
//                     catch (Exception e)
//                     {
//                         Console.WriteLine("❌ Error FCM detail: " + e.Message);
//                     }

//                     if (i + batchSize < list.Count)
//                         await Task.Delay(rnd.Next(1000, 3000)); // 1–3s
//                 }
//             }
//             catch (Exception ex)
//             {
//                 Console.WriteLine("❌ Lỗi NotifyAndNote10Edu: " + ex.Message);
//             }
//         }
//         public async Task SendBulkNotificationV2Async(
//             List<string> allUserNames,
//             string title,
//             string body,
//             string link = null,
//             int badge = 0)
//         {
//             const int batchSize = 50; // Số lượng token mỗi lô
//             const int maxConcurrentRequests = 10; // Số task chạy song song tối đa
//             var semaphore = new SemaphoreSlim(maxConcurrentRequests);

//             var users = await db.Users
//                 .Where(u => allUserNames.Contains(u.UserName))
//                 .ToListAsync();

//             var userIds = users.Select(u => u.Id).ToList();

//             var devices = await db.Devices
//                 .Where(d => userIds.Contains(d.UserId))
//                 .ToListAsync();

//             var tokens = devices
//                 .Where(d => !string.IsNullOrWhiteSpace(d.Token) &&
//                             (d.Type == DeviceType.Android || d.Type == DeviceType.Ios))
//                 .Select(d => d.Token)
//                 .Distinct()
//                 .ToList();

//             var totalBatches = (int)Math.Ceiling((double)tokens.Count / batchSize);

//             for (int i = 0; i < totalBatches; i++)
//             {
//                 var currentBatch = tokens.Skip(i * batchSize).Take(batchSize).ToList();

//                 var tasks = currentBatch.Select(async token =>
//                 {
//                     await semaphore.WaitAsync();
//                     try
//                     {
//                         var formBody = new Dictionary<string, string>
//                         {
//                     { "title", title },
//                     { "body", body },
//                     { "token", token },
//                     { "badge", badge.ToString() },
//                     { "link", link ?? "" },
//                     { "other", link ?? "" },
//                     { "tag", Guid.NewGuid().ToString() },
//                     { "sound" , "default" }
//                         };

//                         await FcmSendV2Async(formBody);
//                     }
//                     catch (Exception ex)
//                     {
//                         //_logger.LogError(ex, $"FCM push failed for token: {token}");
//                         Console.WriteLine($"⚠️ FCM push failed for token {ex}");
//                     }
//                     finally
//                     {
//                         semaphore.Release();
//                     }
//                 });

//                 await Task.WhenAll(tasks);

//                 // Optional: Delay giữa các batch
//                 await Task.Delay(1500);
//             }
//         }

//         public async Task SendBulkNotificationAsync(List<string> userNames, string content, string title = "FHS", int maxRetry = 3)
//         {
//             // Lấy thông tin thiết bị theo UserName (chuyển sang client-side GroupBy)
//             var userDevices = db.Devices
//                 .Include(d => d.User)
//                 .Where(d =>
//                     userNames.Contains(d.User.UserName) &&
//                     (d.Type == DeviceType.Android || d.Type == DeviceType.Ios) &&
//                     !string.IsNullOrWhiteSpace(d.Token) &&
//                     !d.Disabled)
//                 .AsEnumerable() // Chuyển sang LINQ to Objects để xử lý group
//                 .GroupBy(d => d.User.UserName)
//                 .Select(g => g.OrderByDescending(d => d.LastConnection).FirstOrDefault())
//                 .Where(d => d != null) // tránh null
//                 .ToList();

//             var data = new HttpV2Body
//             {
//                 title = title,
//                 body = content,
//                 badge = "1"
//             };

//             var contextList = userDevices
//                 .Select(d => new NotifyRetryContext
//                 {
//                     Devices = new List<Device> { d },
//                     Notify = new NotifyDto
//                     {
//                         UserName = d.User.UserName,
//                         Body = content
//                     }
//                 })
//                 .ToList();


//             // Gửi song song có kiểm soát retry
//             var tasks = contextList.Select(ctx => SendNotificationWithRetryAsync(ctx, maxRetry, "edu10"));
//             await Task.WhenAll(tasks);
//         }

//         public async Task NotifyTest(List<string> allUserNames, string title, string content)
//         {
//             try
//             {
//                 await SendBulkNotificationV2Async(
//                     allUserNames,
//                     title, content
//                 );
//             }
//             catch (Exception e)
//             {
//                 Console.WriteLine("❌ Error FCM detail: " + e.Message);
//             }
//         }



//     }
// }
