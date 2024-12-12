using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using GsHoangAnh.Api;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq; 

namespace GsHoangAnh.Api.Services
{
    public class OptionService
    {
        ApplicationDbContext db;

        IDictionary<string, object> options = null;

        MultiSiteAccessor _multiSiteAccessor;

        AppSettings appSettings;

        bool isProduction;

        public OptionService(ApplicationDbContext db, IHostingEnvironment env,
            MultiSiteAccessor msAccessor, IOptionsSnapshot<AppSettings> appSettingsSnapshot)
        {
            this.db = db;
            this.appSettings = appSettingsSnapshot.Value;
            this._multiSiteAccessor = msAccessor;
            this.isProduction = env.IsProduction();
            this.GetAll();
        }

        public IDictionary<string, object> Items
        {
            get
            {
                return options;
            }
        }

        public object this[string key]
        {
            get
            {
                return GetOption(key);
            }
        }

        private void GetAll()
        {
            try
            {
                var list = db.Options.ToList();
                var allOptions = new Dictionary<string, object>(StringComparer.CurrentCultureIgnoreCase);

                //options
                list.ForEach(item =>
                {
                    try
                    {
                        allOptions[item.Name] = Newtonsoft.Json.JsonConvert.DeserializeObject(item.Value);
                    }
                    catch
                    {
                        allOptions[item.Name] = item.Value;
                    }
                });

                //appSetings -> chỉ lấy DefaultLocale
                allOptions["DefaultLocale"] = appSettings.DefaultLocale;

               // StringeeConfig stringeeConfig = _multiSiteAccessor.GetStringeeConfig() ?? new StringeeConfig();
               

                this.options = allOptions;

            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("does not exist"))
                {
                    //db chưa khởi tạo, trả về option rỗng
                    this.options = new Dictionary<string, object>();
                }
                else
                {
                    //if (!isProduction)
                    //{
                    //var x = db.Database.GetDbConnection().ConnectionString;
                    //throw new Exception("OptionServiceGetAll: Một vài lần lỗi chỗ này", new Exception(x, ex));
                    //}
                    this.options = new Dictionary<string, object>();
                }
            }
        }

        public bool HasOption(string key)
        {
            return options.ContainsKey(key);
        }

        public object GetOption(string key, object defaultValue = null)
        {
            if (options.ContainsKey(key))
            {
                return options[key];
            }
            return defaultValue;
        }

        public TType GetOption<TType>(string key)
        {
            return GetOption<TType>(key, default(TType));
        }

        public TType GetOption<TType>(string key, TType defaultValue)
        {
            var value = GetOption(key);

            if (value == null) return defaultValue;

            if (value is JToken)
            {
                try
                {
                    return (value as JToken).ToObject<TType>();
                }
                catch
                {
                    return defaultValue;
                }
            }

            try
            {
                return (TType)Convert.ChangeType(value, typeof(TType));
            }
            catch
            {
                try
                {
                    var stringValue = JsonConvert.SerializeObject(value);
                    return JsonConvert.DeserializeObject<TType>(stringValue);
                }
                catch
                {
                    return defaultValue;
                }
            }
        }

        public Option SetOption(string name, dynamic value)
        {
            if (value == null) return null;

            var found = FindByName(name);

            if (found != null)
            {
                found.Value = Newtonsoft.Json.JsonConvert.SerializeObject(value);
                db.SaveChanges();
            }
            else
            {
                found = new Option
                {
                    Name = name,
                    Value = Newtonsoft.Json.JsonConvert.SerializeObject(value)
                };

                db.Options.Add(found);

                db.SaveChanges();
            }
            options[name] = value;

            return found;
        }
        public void RemoveOption(string name)
        {
            var found = FindByName(name);
            if (found != null)
            {
                db.Options.Remove(found);
                options.Remove(name);
                db.SaveChanges();
            }
        }

        private Option FindByName(string name)
        {
            return db.Options.Where(item => item.Name.ToLower() == name.ToLower()).FirstOrDefault();
        }
    }
}