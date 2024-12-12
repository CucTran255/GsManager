using GsHoangAnh.Api;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.Services.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options; 

namespace GsHoangAnh.Api.Services
{
    public class CommonService
    {
        IHostingEnvironment _env;
        IOptionsSnapshot<AppSettings> _appSettingsSnapshot;
        ApplicationDbContext _db;
        AppSettings _appSettings;
        OptionService _options; 
        SyntaxHelper _syntaxHelper; 
        UserHelper _userHelper;
        LogHelper _logHelper;
       // StringeeHelper _stringeeHelper;  
        MultiSiteAccessor _multiSiteAccessor;
        IHttpContextAccessor _httpContextAccessor;
        //UploadService _uploadService;


        public SyntaxHelper SyntaxHelper
        {
            get
            {
                if (_syntaxHelper == null)
                {
                    _syntaxHelper = new SyntaxHelper(_db, _options);
                }
                return _syntaxHelper;
            }
        }
 

        public UserHelper UserHelper
        {
            get
            {
                if (_userHelper == null)
                {
                    _userHelper = new UserHelper(_db);
                }
                return _userHelper;
            }
        }

        public LogHelper LogHelper
        {
            get
            {
                if (_logHelper == null)
                {
                    _logHelper = new LogHelper(_db);
                }
                return _logHelper;
            }
        }

        // public StringeeHelper StringeeHelper
        // {
        //     get
        //     {
        //         if (_stringeeHelper == null)
        //         {
        //             var stringeeConfig = this._multiSiteAccessor.GetStringeeConfig();
        //             _stringeeHelper = new StringeeHelper(stringeeConfig, _db);
        //         }
        //         return _stringeeHelper;
        //     }
        // }

  
 
        
        public CommonService(ApplicationDbContext db, IHostingEnvironment env, OptionService options, IOptionsSnapshot<AppSettings> appSettings, MultiSiteAccessor multisiteAccessor)
        {
            this._db = db;
            this._options = options;
            this._appSettings = appSettings.Value;
            this._env = env;
            this._multiSiteAccessor = multisiteAccessor;
            this._appSettingsSnapshot = appSettings;
        }

        public void SetDbContext(ApplicationDbContext db)
        {
            this._db = db;
            this._options = new OptionService(db, _env, _multiSiteAccessor, _appSettingsSnapshot);
          
            _syntaxHelper = null; 
            _userHelper = null;
            _logHelper = null;
            //_stringeeHelper = null; 
           // _convertHelper = null;
           // _uploadService = null;
        }
    }
}