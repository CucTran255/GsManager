using Microsoft.Extensions.Configuration;

namespace GsHoangAnh.Api
{
    public static class ConfigurationExtensions
    {
        public static string GetUploadFolder(this IConfiguration configuration, string hostname = "Default")
        {
            return configuration.GetValue<string>($"Sites:{hostname}:UploadFolder");
        }

        public static string GetLicenseKey(this IConfiguration configuration, string hostname = "Default")
        {
            return configuration.GetValue<string>($"Sites:{hostname}:LicenseKey");
        }

        public static StringeeConfig GetStringeeConfigByHost(this IConfiguration configuration, string hostname = "Default")
        {
            StringeeConfig result = new StringeeConfig();
            configuration.GetSection($"Sites:{hostname}:StringeeConfig").Bind(result);
            return string.IsNullOrWhiteSpace(result.ApiKey) ? null : result;
        }

        public static string GetConnectionStringByHost(this IConfiguration configuration, string hostname = "Default", string svName = "DefaultConnection")
        {
            if (string.IsNullOrWhiteSpace(svName))
                svName = "DefaultConnection";
            return configuration.GetValue<string>($"ConnectionStrings:{svName}");
            //return configuration.GetValue<string> ($"Sites:{hostname}:ConnectionString");

            //return configuration.GetValue<string>($"Server=10.199.15.16,1433;Database=fhsappprod;User ID=fhsappprod;Password=1qazXSW2;MultipleActiveResultSets=true;");

            //return configuration.GetValue<string>($"ConnectionStrings:DefaultConnection");
        }

        public static string GetExternalServiceUrl(this IConfiguration configuration, string serviceName)
        {
            return configuration.GetValue<string>("ExternalServiceUrls:" + serviceName);
        }
    }
}