using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;


namespace GsHoangAnh.Api
{
    [NotMapped]
    public class AppSettings
    {
        public AppSettings()
        {
            DefaultLocale = "vi";

            UploadImageConfig = new UploadImageConfig
            {
                DefaultImageQuality = 90,
                MaxImageWidth = 1920,
                MaxImageHeight = 1080,
                DefaultThumbnailQuality = 90,
                DefaultThumbnailWidth = 200,
                DefaultThumbnailHeight = 200
            };

            FirebaseConfig = new FirebaseConfig
            {
                //ApiKey = "AAAAfggHhA0:APA91bEhFhO0VR7Ujd8iYIKdf23rD0OGGkq_amTktbZEDuckbDk20flrNXUNAYHkvjZ46CfX72uaAJZZA8QLSC2UWK94maWKteNCWJfiYvIdgNOqRmf_cd1qPu3SdyvIMf4satuG6DtG",
                //SenderId = "541300589581",
                ApiKey = "AAAAByohPEg:APA91bGUGwy9ZgD4_Lt8jtgfoGZrWZn3bGufcIr5X55EaDUYFc1x-fQ8owsPzTCCl_ue7shBEd78RPl2hQQBQUi7lk4nzqy26e3v_lDnDBLHJ0TnF2MaCAVimDRUbJ9fUvRPAleOZseK",
                SenderId = "30771592264"
            };

            Logging = new LoggingConfig
            {
                IncludeScopes = true,
                LogLevel = new LoggingConfig.AppLogLevel
                {
                    Default = Microsoft.Extensions.Logging.LogLevel.Debug,
                    GsHoangAnh = Microsoft.Extensions.Logging.LogLevel.Debug,
                    System = Microsoft.Extensions.Logging.LogLevel.Information,
                    Microsoft = Microsoft.Extensions.Logging.LogLevel.Information
                }
            };

            Sites = new Dictionary<string, SiteConfig>();

            ExternalServiceUrls = new ExternalServiceUrls
            {
                Sms = "http://brand.smsm.vn/api",
                License = "http://license.gs.hoanganh"
            };

            Kestrel = new AppKestrel
            {
                Endpoints = new Dictionary<string, AppKestrel.AppEndPoint> { { "Http", new AppKestrel.AppEndPoint () }
                }
            };

            FacebookConfig = new FacebookConfig
            {
                AppId = "766865843670867",
                AppSecret = "cf7d40807ff9cc258468ba191a729058",
                Ver = "v3.2"
            };

            ZaloConfig = new ZaloConfig
            {
                AppId = "1743115556670892307",
                AppSecret = "FlbKPmaR43H9N5PR75NT",
            };

            HDataConfig = new HDataConfig
            {
                ApiKey = "9e8edce7-f1d9-4e4a-bb26-af93a360c8c4"
            };

            GoogleConfig = new GoogleConfig
            {
                SmtpUser = "fhs.psit@gmail.com",
                SmtpPass = "23986634",
                SmtpHost = "smtp.gmail.com",
                SmtpPort = 587
            };
        }

        public bool Debug { get; set; }
        public string DefaultLocale { get; set; }
        public Dictionary<string, SiteConfig> Sites { get; set; }
        public UploadImageConfig UploadImageConfig { get; set; }
        public FirebaseConfig FirebaseConfig { get; set; }
        public VnWifiAccount VnWifiAccount { get; set; }
        public ZaloConfig ZaloConfig { get; set; }
        public FacebookConfig FacebookConfig { get; set; }
        public GoogleConfig GoogleConfig { get; set; }
        public HDataConfig HDataConfig { get; set; }
        public ExternalServiceUrls ExternalServiceUrls { get; set; }
        public LoggingConfig Logging { get; set; }
        public AppKestrel Kestrel { get; set; }
    }

    #region classes

    public class ExternalServiceUrls
    {
        public string Sms { get; set; }
        public string License { get; set; }
    }

    public class UploadImageConfig
    {
        public int DefaultImageQuality { get; set; }
        public int MaxImageWidth { get; set; }
        public int MaxImageHeight { get; set; }
        public int DefaultThumbnailQuality { get; set; }
        public int DefaultThumbnailWidth { get; set; }
        public int DefaultThumbnailHeight { get; set; }
    }

    public class FirebaseConfig
    {
        public string ApiKey { get; set; }
        public string SenderId { get; set; }
    }

    public class HDataConfig
    {
        public string ApiKey { get; set; }
    }

    public class StringeeConfig
    {
        public string ApiKey { get; set; }
        public string SecretKey { get; set; }
        public int Rate { get; set; }
        public string[] HotLines { get; set; }
    }
    public class WifiConfig
    {
        public string CustomerId { get; set; }
        public string StartDate { get; set; }
        public int Provider { get; set; } = 2;
        public string SecretKey { get; set; }
    }
    public class VnWifiAccount
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
    public class ZaloConfig
    {
        public string AppId { get; set; }
        public string AppSecret { get; set; }
        public string CallbackKey { get; set; }
    }
    public class FacebookConfig
    {
        public string AppId { get; set; }
        public string AppSecret { get; set; }
        public string Ver { get; set; }
    }

    public class GoogleConfig
    {
        public string AppId { get; set; }
        public string SmtpUser { get; set; }
        public string SmtpPass { get; set; }
        public string SmtpHost {get;set;}
        public int SmtpPort {get;set;}
    }

    public class AppKestrel
    {
        public Dictionary<string, AppEndPoint> Endpoints { get; set; }

        public class AppEndPoint
        {
            public string Url { get; set; }
        }
    }

    public class SiteConfig
    {
        public string ConnectionString { get; set; }
        public string LicenseKey { get; set; }
        public string UploadFolder { get; set; }
    }

    public class LoggingConfig
    {
        public bool IncludeScopes { get; set; }
        public AppLogLevel LogLevel { get; set; }

        public class AppLogLevel
        {
            [JsonConverter(typeof(StringEnumConverter))]
            public LogLevel Default { get; set; }

            [JsonConverter(typeof(StringEnumConverter))]
            public LogLevel GsHoangAnh { get; set; }

            [JsonConverter(typeof(StringEnumConverter))]
            public LogLevel System { get; set; }

            [JsonConverter(typeof(StringEnumConverter))]
            public LogLevel Microsoft { get; set; }
        }
    }
    #endregion
}