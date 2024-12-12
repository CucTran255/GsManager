using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace GsHoangAnh.Site
{
    public static class WebClientExtensions
    {
        public static async Task<string> UploadAsJsonAsync<T>(
            this WebClient client, string url, T data)
        {
            return await client.UploadAsJsonAsync(url, "POST", data);
        }

        public static async Task<string> UploadAsJsonAsync<T>(
            this WebClient client, string url, string method, T data)
        {
            JsonSerializerSettings ssettings = new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            };

            var dataAsString = JsonConvert.SerializeObject(data, ssettings);

            client.Encoding = System.Text.Encoding.UTF8;

            client.Headers["accept"] = "application/json";
            client.Headers["accept-encoding"] = "gzip, deflate";
            client.Headers["Content-Type"] = "application/json;charset=UTF-8";

            return await client.UploadStringTaskAsync(url, method, dataAsString);
        }
    }
}