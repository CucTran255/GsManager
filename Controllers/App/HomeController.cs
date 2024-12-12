using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GsHoangAnh.Api.Controllers
{
    public class HomeController : BaseController
    {
        [Route("test")]
        public IActionResult TetSQl(string healthDate, int temp = 0)
        {
            // var query = string.Format(@"select h.* from Healths as h inner join Users as u on h.UserName = u.UserName 
            //                 where convert(nvarchar(10), h.HealthDate, 112) = '{0}' and h.Temperature>{1}", healthDate, temp);
            // var data = FormatHealthSQL(query);
            // return Json(new
            // {
            //     total = data.Count(),
            //     first = data.FirstOrDefault()
            // });
            return null;
        }

        public IActionResult Index(int i = 0)
        {
            int count = 0;
            if (i == 0)
            {
                var items = new List<String>();
                items.Add("Gs Hoàng Anh");
                items.Add("0987.910.151");
                items.Add("Trung tâm Thông tin");
                items.Add("Kỳ Anh, Hà Tĩnh");
                items.Add("Hotline: 0987.910.151");
                return Json(new
                {
                    app = "Gs Manager v1.001.1",
                    lastDate = "2024-05-24 16:07",
                    success = "Welcome to IT Department",
                    warning = "Đừng lấy dữ liệu bậy bạ, thể giới đang tốt đẹp lắm!",
                    //items = items
                });
            }
            else if (i == 1)
            {
                return null;
                // string msg = null;
                // var item = new Product();
                // bool canConnect = false;
                // try
                // {
                //     count = db1516.Consigns.Count();
                //     canConnect = true;
                // }
                // catch (Exception ex)
                // {
                //     msg = ex.Message;
                //     return Json(new
                //     {
                //         CanConnect = canConnect,
                //         ConnectionString = canConnect ? db1516.Database.GetDbConnection().ConnectionString : null,
                //         Error = msg,
                //         Count = count,
                //         Detail = ex
                //     });
                // }

                // return Json(new
                // {
                //     CanConnect = canConnect,
                //     ConnectionString = canConnect ? db1516.Database.GetDbConnection().ConnectionString : null,
                //     Error = msg,
                //     Count = count,
                // });
            }
            else
            {
                string msg = null;
                //var item = new Health(); 
                bool canConnect = false;
                try
                {
                    count = db.Roles.Count();
                    canConnect = true;
                }
                catch (Exception ex)
                {
                    msg = ex.Message;
                    return Json(new
                    {
                        CanConnect = canConnect,
                        ConnectionString = canConnect ? db.Database.GetDbConnection().ConnectionString : null,
                        Error = msg,
                        Count = count,
                        Detail = ex
                    });
                }

                return Json(new
                {
                    CanConnect = canConnect,
                    ConnectionString = canConnect ? db.Database.GetDbConnection().ConnectionString : null,
                    Error = msg,
                    Count = count,

                });
            }
        }

        public IActionResult Home()
        {
            string msg = null;
            List<Log> items = null;
            bool canConnect = false;
            try
            {
                items = db.Logs.ToList();
                canConnect = true;
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }

            return Json(new
            {
                CanConnect = canConnect,
                ConnectionString = canConnect ? db.Database.GetDbConnection().ConnectionString : null,
                Error = msg,
                Items = items
            });
        }

        [Route("logs")] //log file date.txt
        public IActionResult ReadLogs(string date = "", int page = 1, int pagesize = 30,
        string search = "", int orderBy = 0, string deleteUserName = "", bool isDelete = false)
        {

            if (string.IsNullOrWhiteSpace(date))
            {
                return Error("date is null");
            }
            string path = "";
            try
            {

                var query = new List<ReadFileHealth>();

                string startupPath = System.IO.Directory.GetCurrentDirectory();
                //string path = string.Format(@"{0}\logs\{1}.txt", startupPath, date);
                var nameFile = date;
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), string.Format("health{0}.txt", nameFile));
                System.IO.FileInfo file = new System.IO.FileInfo(path);
                if (!file.Exists)
                {
                    //System.IO.Directory.CreateDirectory("logs");
                    FileStream fs = System.IO.File.Create(path);
                    fs.Close();
                    return Error(new { Message = string.Format("File {0}.txt is not exist", date), path = path });
                }
                if (isDelete)
                {
                    System.IO.File.Delete(path);
                    return Json(new { Message = "Delete success file: " + file, path = path });

                }

                var data = System.IO.File.ReadAllLines(path);
                if (data.Any())
                {
                    int i = 0;
                    foreach (string line in data)
                    {
                        i++;
                        query.Add(new ReadFileHealth { log = line, order = i });
                    }
                    //Xóa 1 VNW ra khỏi log
                    if (!string.IsNullOrWhiteSpace(deleteUserName))
                    {
                        //Step1: remove list
                        System.IO.File.WriteAllText(path, String.Empty);
                        //step2: remove list and rewrite file
                        var list = query.Where(t => !t.log.Contains(deleteUserName)).ToList();
                        if (list.Any())
                        {
                            using (StreamWriter w = System.IO.File.AppendText(path))
                            {
                                list.ForEach(item =>
                                {
                                    //write
                                    w.WriteLine(item.log);
                                });
                                w.Close();
                            }

                        }
                    }

                    if (orderBy == 0)
                    {
                        var list = query.Where(t => search == "" || t.log.Contains(search)).OrderBy(t => t.order);
                        return Json(new
                        {
                            date = date,
                            path = path,
                            page = page,
                            pagesize = pagesize,
                            total = query.Count(),
                            totalSearch = list != null ? list.Count() : 0,
                            items = list != null ? list.Skip((page - 1) * pagesize).Take(pagesize) : null
                        });
                    }
                    else
                    {
                        var list = query.Where(t => search == "" || t.log.Contains(search)).OrderByDescending(t => t.order);
                        return Json(new
                        {
                            date = date,
                            path = path,
                            page = page,
                            pagesize = pagesize,
                            total = query.Count(),
                            totalSearch = list != null ? list.Count() : 0,
                            items = list != null ? list.Skip((page - 1) * pagesize).Take(pagesize) : null
                        });
                    }
                }
                return Json(new
                {
                    date = date,
                    path = path,
                    total = query.Count()
                });
            }
            catch (Exception ex)
            {
                return Error(new
                {
                    status = "Server error",
                    path = path,
                    Message = ex.Message,
                    detail = ex
                });
            }
        }

       

        [HttpPost("sendLine")]
        public async Task<IActionResult> SendLine(SmokeMessages body) //[FromBody]
        {
            try
            {
                if (string.IsNullOrWhiteSpace(body.Messages))
                    return Error("messages is required");
                var url = string.Format("https://notify-api.line.me/api/notify?message={0}", body.Messages);

                var client = new HttpClient();
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                client.DefaultRequestHeaders.TryAddWithoutValidation("Content-Type", "application/json and multipart/form-data");
                client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + body.AccessToken);

                //var content = new ByteArrayContent(messageBytes);
                // we need to send a request with multipart/form-data
                var content = new MultipartFormDataContent();
                content.Add(new StreamContent(body.File.OpenReadStream()), "imageFile", body.File.FileName);

                var response = client.PostAsync(url, content).Result;
                if (response.IsSuccessStatusCode)
                {
                    var result = response.Content.ReadAsByteArrayAsync().Result;
                }
                else
                {
                    var result = response.Content.ReadAsStringAsync().Result;
                    return Error(result);
                }
                return Success();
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

        // private readonly ILogger _logger;
        // [Route("svLogs")] //log file date.txt
        // public IActionResult ServerLogs(ILogger<BackgroundService> logger)
        // {
        //     _logger = logger;
        //     return Json
        // }

        public class ReadFileHealth
        {
            public int order { get; set; }
            public string log { get; set; }
        }

        public class BodySQL
        {
            public string query { get; set; }
        }

        public class SmokeMessages
        {
            public SmokeMessages()
            {
                To = "Uec28d9fb362d81af5c1fd7babe0d9262";
                //AccessToken = "S5krotbGvv1JSDQxwAjuJKI5sLj/zVYE+IT/qafYuMRZzE4HDAQgcAfYSsxJJzs82Djv6Vz7I/FshPozLXDGIJhPlnM6JElU3trejWLkByhCirpirhNVYtaQ2wWzHZeDW6o9J2unFp4P8cNW2PMjSgdB04t89/1O/w1cDnyilFU=";
                AccessToken = "sGMklvF8Ns5lPqwbhFZSRhWXKh2AlKO4a0dOmAMzlJB";
            }
            public string To { get; set; }
            public string Messages { get; set; }


            public string AccessToken { get; set; }

            public string Data { get; set; }

            public IFormFile File { get; set; }
        }
    }
}