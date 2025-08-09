using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Options;
using Flurl;
using Flurl.Http;
using System.Net.Http.Headers;
using System.IO;

namespace GsHoangAnh.Api.Services
{
    public class BackgroundService : IHostedService, IDisposable
    {
        static bool Started = false;
        private List<string> _actionUrls;
        private readonly ILogger _logger;
        private Timer _timer;
        private int _count;

        private IServiceProvider _services;

        public BackgroundService(ILogger<BackgroundService> logger, IServiceProvider services)
        {
            _count = 0;
            _logger = logger;
            _services = services;
            // _actionUrls = new List<string> {
            //     "/background/CheckAndExecuteAutomation",
            //     "/background/CheckAndNotifyJob",
            //     "/background/CheckAndNotifyContract",
            // };

        }

        private async void Run(object state)
        {
            var date = DateTime.Now;
            if (date.Hour == 7 && (1 < date.Minute && date.Minute < 7))
            {
                LogFoodSync("F7:01");//ghi lại việc if(7:01) này đã được thực thi
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyAuto();
                }
            }

            if (1 < date.Minute && date.Minute < 7)//1 tiếng sẽ thông báo 1 lần.
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyPhoneAuto();
                }
            }

            //#2.Sync food order
            // Đồng bộ đơn hàng thực phẩm tại 21:40
            if (date.Hour == 21 && (39 <= date.Minute && date.Minute <= 48))
            {
                LogFoodSync("F21:40");//ghi lại việc if(21:40) này đã được thực thi
                using (var scope = _services.CreateScope())
                {
                    // Gọi hàm đồng bộ thực phẩm
                    var notify = scope.ServiceProvider.GetRequiredService<SyncNotifyService>();
                    await notify.SyncFoodOrder();
                }
            }

            //#3. gửi thông báo note, notify (10 phút rèn luyện)
            if ((date.Hour == 8 || date.Hour == 20) && (1 <= date.Minute && date.Minute <= 7))
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyAndNote10Edu();
                }
            }
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (!Started)
            {
                Started = true;
                _logger.LogInformation("Background Service is Started.");

                // Gọi sau khi ứng dụng bắt đầu 1 phút, tiếp tục gọi sau mỗi 5 phút
                _timer = new Timer(Run, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
            }
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            Started = false;

            _logger.LogInformation("Background Service is stopping.");

            _timer?.Change(Timeout.Infinite, 0);

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }

        public void CallBackgroundRequest(List<string> allHosts)
        {
            _logger.LogInformation("Background service begin call: " + string.Join(',', allHosts));
            var time = DateTime.Now.ToString("HH:mm:ss");
            foreach (var host in allHosts)
            {
                foreach (var action in _actionUrls)
                {
                    Task.Run(async () =>
                    {
                        var request = host.AppendPathSegment(action).SetQueryParam("time", time);
                        var url = request.ToString();
                        _logger.LogInformation("Background service call for " + url);
                        try
                        {
                            //var result = await request.GetStringAsync();
                            // _logger.LogInformation("Background service call for " + url + " result: " + result);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogInformation("Background service call for " + url + " error: " + ex.Message);
                        }
                    });
                    Task.Delay(500).Wait();
                }
            }


        }


        public async void CallDb(List<string> allHosts)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    string url = (allHosts.Count() > 0 && !string.IsNullOrEmpty(allHosts[0])) ? allHosts[0] : "https://localhost:5001";
                    client.BaseAddress = new Uri(url);
                    client.DefaultRequestHeaders.Accept.Clear();
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    try
                    {
                        HttpResponseMessage response = await client.GetAsync("/api/persons/autoLeaveUser");
                        if (response.IsSuccessStatusCode)
                        {
                            // var results = await response.Content.ReadAsStreamAsync();
                        }
                        else
                        {
                            url = "http://203.162.251.204/FHS_COVID";
                            client.BaseAddress = new Uri(url);
                            client.DefaultRequestHeaders.Accept.Clear();
                            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                            response = await client.GetAsync("/api/persons/autoLeaveUser");
                        }
                    }
                    catch
                    {

                    }
                }
            }
            catch { }
        }

        private void LogFoodSync(string func)
        {
            string logDirectory = "logs";
            string logFilePath = Path.Combine(logDirectory, "log_food_sync.txt");

            // Tạo thư mục "logs" nếu chưa tồn tại
            Directory.CreateDirectory(logDirectory);

            string logEntry = $"{func}: " + $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}";//chương trình đã chạy vào hàm này{Environment.NewLine}

            if (!File.Exists(logFilePath))
            {
                File.WriteAllText(logFilePath, logEntry);
            }
            else
            {
                string existingContent = File.ReadAllText(logFilePath);
                //File.WriteAllText(logFilePath, logEntry + existingContent);
                File.WriteAllText(logFilePath, logEntry + Environment.NewLine + existingContent);
            }
        }


    }
}