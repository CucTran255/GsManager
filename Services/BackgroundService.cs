using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.IO;

namespace GsHoangAnh.Api.Services
{
    public class BackgroundService : IHostedService, IDisposable
    {
        static bool Started = false;
        private readonly List<string> _actionUrls = new List<string>(); // tránh null
        private readonly ILogger _logger;
        private Timer _timer;
        private int _count;
        private readonly IServiceProvider _services;

        public BackgroundService(ILogger<BackgroundService> logger, IServiceProvider services)
        {
            _count = 0;
            _logger = logger;
            _services = services;
        }

        private async void Run(object state)
        {
            var date = DateTime.Now;

            // 7h:01~07: gọi NotifyAuto
            if (date.Hour == 7 && (1 < date.Minute && date.Minute < 7))
            {
                LogFoodSync("F7:01");
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyAuto();
                }
            }

            // Mỗi giờ: phút 02~06 → NotifyPhoneAuto
            if (1 < date.Minute && date.Minute < 7)
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyPhoneAuto();
                }
            }

            // 21:39~48: Đồng bộ đơn hàng
            if (date.Hour == 21 && (39 <= date.Minute && date.Minute <= 48))
            {
                LogFoodSync("F21:40");
                using (var scope = _services.CreateScope())
                {
                    var sync = scope.ServiceProvider.GetRequiredService<SyncNotifyService>();
                    await sync.SyncFoodOrder();
                }
            }

            // 8h / 20h: phút 01~07 → gửi notify 10 phút
            if ((date.Hour == 11 && (10 <= date.Minute && date.Minute <= 15)) || (date.Hour == 8 || date.Hour == 20) && (1 <= date.Minute && date.Minute <= 7))
            {
                LogFoodSync("D" + date.Hour);
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<FirebaseService>();
                    await notify.NotifyAndNote10Edu();
                }
            }
            //Gui thong bao neu chua roi khoi nha may (moi gio deu kiem tra)
            if (0 <= date.Minute && date.Minute < 7)
            {
                using (var scope = _services.CreateScope())
                {
                    var notify = scope.ServiceProvider.GetRequiredService<SyncNotifyService>();
                    await notify.SyncManagerNotifyExistFactory();
                }
            }
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (!Started)
            {
                Started = true;
                _logger.LogInformation("Background Service is Started.");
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

        public void Dispose() => _timer?.Dispose();

        public void CallBackgroundRequest(List<string> allHosts)
        {
            _logger.LogInformation("Background service begin call: " + string.Join(',', allHosts));
            var time = DateTime.Now.ToString("HH:mm:ss");
            if (_actionUrls.Count == 0) return;

            foreach (var host in allHosts)
            {
                foreach (var action in _actionUrls)
                {
                    Task.Run(() => { /* bỏ qua – đã comment phần gọi thực */ });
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
                    string url = (allHosts.Count > 0 && !string.IsNullOrEmpty(allHosts[0]))
                        ? allHosts[0]
                        : "https://localhost:5001";
                    client.BaseAddress = new Uri(url);
                    client.DefaultRequestHeaders.Accept.Clear();
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    try
                    {
                        var response = await client.GetAsync("/api/persons/autoLeaveUser");
                        if (!response.IsSuccessStatusCode)
                        {
                            url = "http://203.162.251.204/FHS_COVID";
                            client.BaseAddress = new Uri(url);
                            client.DefaultRequestHeaders.Accept.Clear();
                            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                            response = await client.GetAsync("/api/persons/autoLeaveUser");
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void LogFoodSync(string func)
        {
            string logDirectory = "logs";
            string logFilePath = Path.Combine(logDirectory, "log_food_sync.txt");
            Directory.CreateDirectory(logDirectory);

            string logEntry = $"{func}: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
            if (!File.Exists(logFilePath))
            {
                File.WriteAllText(logFilePath, logEntry);
            }
            else
            {
                string existing = File.ReadAllText(logFilePath);
                File.WriteAllText(logFilePath, logEntry + Environment.NewLine + existing);
            }
        }
    }
}
