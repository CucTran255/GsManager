using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Net;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using GsHoangAnh.Site;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using System.Net.Http;
using System.Web;
using System.Net.Http.Headers;
using GsHoangAnh.Api.RequestBody;

namespace GsHoangAnh.Api.Services
{
    public class FhsNoteService
    {
        private readonly HttpClient _httpClient;
        private readonly HttpClient _client;
        ApplicationDbContext db;

        string host;

        public FhsNoteService(ApplicationDbContext db, IOptionsSnapshot<AppSettings> appSettings = null, IHttpContextAccessor httpcontextAcc = null)
        {
            this.db = db;
            this.host = httpcontextAcc?.HttpContext != null ? httpcontextAcc.HttpContext.Request.Host.Host : "unknow";
            _client = new HttpClient();
        }

        public async Task SendNoteAsync(BodyFhsNote data)
        {
            try
            {
                var formBody = new Dictionary<string, string> {
                                   { "receiverTo", data.To },
                                   { "mailSubject", data.Subject },
                                   { "systemName", "FHS-System自動" },
                                   { "mailContent", data.Content},
                                   { "receiverCc", ""},
                                   { "systemOwner", ""} };

                await NoteNotifyAsync(formBody, "");
            }
            catch { }

        }

        private async Task NoteNotifyAsync(Dictionary<string, string> data, string detail)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var contentType = new MediaTypeWithQualityHeaderValue("application/json");
                    var baseAddress = "http://10.199.15.92:8920";
                    var api = "/NotesSend";
                    httpClient.BaseAddress = new Uri(baseAddress);
                    httpClient.DefaultRequestHeaders.Accept.Add(contentType);

                    var jsonData = JsonConvert.SerializeObject(data);
                    var contentData = new StringContent(jsonData, Encoding.UTF8, "application/json");

                    var response = await httpClient.PostAsync(api, contentData);

                    if (response.IsSuccessStatusCode)
                    {
                        var stringData = await response.Content.ReadAsStringAsync();
                        var result = JsonConvert.DeserializeObject<object>(stringData);
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }

        public async Task SendNotificationAsync(string[] users, string title = "FHS Notify", string content = "")
        {
            var requestUri = "http://server2-ip-address/sends"; // Thay đổi địa chỉ IP của server 2

            var requestData = new
            {
                users = users,
                title = title,
                content = content
            };

            var json = JsonConvert.SerializeObject(requestData);
            var contentString = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(requestUri, contentString);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Notification sent successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to send notification. Status code: {response.StatusCode}");
            }
        }

        #region 20241030 SSO, Single Sign On
        public async Task<bool> CheckUserAsync(string username, string password)
        {
            return !string.IsNullOrWhiteSpace(await GetTokenSSOAsync(username, password));
        }

        public async Task<UserHuResModel> GetYourHRAsync(string username, string token)
        {
            var userRs = await GetMemberHROnSSOAsync(username, token);
            if (userRs != null)
                return userRs;
            string code1 = "eyJhbGci5UzI1NiI1cCI6IkpXVCJ9";
            string code2 = "H2BBuijU6s";
            string code3 = "2BBurRsi5qloDiXRem";
            var user = await db.Users.FirstOrDefaultAsync(t => t.UserName == username);
            var psw = user.DesUser.Replace(code1, "").Replace(code2, "").Replace(code3, "");
            token = await GetTokenSSOAsync(username, psw);
            return await GetMemberHROnSSOAsync(username, token);
        }

        protected async Task<string> GetTokenSSOAsync(string username, string password)
        {
            try
            {
                var model = new LoginOAModel
                {
                    username = username,
                    password = password
                };
                string url = "https://www.fhs.com.tw/LogonAuthN/AccountNT";
                var json = JsonConvert.SerializeObject(model);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();

                    LoginResultModel rs = JsonConvert.DeserializeObject<LoginResultModel>(responseBody);
                    if (rs != null && !string.IsNullOrWhiteSpace(rs.access_token))
                        return rs.access_token;
                }
                url = "https://www.fhs.com.tw/LogonAuthN/AccountNonNT";
                response = await _client.PostAsync(url, content);
                if (response.IsSuccessStatusCode)
                {
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();

                    LoginResultModel rs = JsonConvert.DeserializeObject<LoginResultModel>(responseBody);
                    return (rs != null && !string.IsNullOrWhiteSpace(rs.access_token)) ? rs.access_token : "";
                }
            }
            catch (Exception ex)
            {
                // Log or handle the exception as needed
                Console.WriteLine($"Error during SSO logon: {ex.Message}");
            }

            return "";
        }

        protected async Task<UserHuResModel> GetMemberHROnSSOAsync(string username, string token)
        {
            try
            {
                var login = new LoginHRModel
                {
                    username = username,
                };
                string url = "https://www.fhs.com.tw/LogonAuthN/MemberHR";
                var json = JsonConvert.SerializeObject(login);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Thêm Authorization header với Bearer token
                _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                var response = await _client.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();

                    BodyHuRe rs = JsonConvert.DeserializeObject<BodyHuRe>(responseBody);
                    if (rs != null && rs.User != null)
                    {
                        var model = rs.User;
                        return new UserHuResModel
                        {
                            CompanyCode = model.CompanyCode,
                            DepartmentCode = model.DepartmentCode,
                            DepartmentName = model.DepartmentName,
                            EmployeeId = model.EmployeeId,
                            Name = model.Name,
                            //
                            NewDutyId = model.NewDutyId,
                            NewDutyName = model.NewDutyName,
                            //
                            Manager = model.Manager,
                            ManagerName = model.ManagerName,
                            Agent1 = model.Agent1,
                            AgentName1 = model.AgentName1,
                            Agent2 = model.Agent2,
                            AgentName2 = model.AgentName2,
                            Agent3 = model.Agent3,
                            AgentName3 = model.AgentName3,
                            Agent4 = model.Agent4,
                            AgentName4 = model.AgentName4,
                            Agent5 = model.Agent5,
                            AgentName5 = model.AgentName5,
                            Telephone = model.Telephone
                        };
                        // var appUser = new ApplicationUser
                        // {
                        //     UserName = model.username,
                        //     Status = IdentityStatus.Active,
                        //     PhoneNumber = rs.PhoneNumber,
                        //     FullName = rs.FullName,
                        //     CompanyCode = rs.CompanyCode,
                        //     JoinDate = rs.JoinDate,
                        //     Birthday = rs.Birthday,
                        //     EmailConfirmed = true
                        // };
                    }
                }
            }
            catch (Exception ex)
            {
                // Log or handle the exception as needed
                Console.WriteLine($"Error during SSO logon: {ex.Message}");
            }

            return null;
        }

        #endregion

    }

    public class BodyFhsNote
    {
        public string To { set; get; }
        public string Subject { set; get; }
        public string SystemName { set; get; }
        public string Content { set; get; }
    }

    public class BodyHuRe
    {
        public string Success { get; set; }
        public string Message { get; set; }
        public UserHuResModel User { get; set; }
    }

    public class LoginHRModel
    {
        public string username { get; set; }
    }
}
