using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Lib;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SpaServices.Webpack;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using GsHoangAnh.Api.Hubs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Redsand.Site.Services;
using Microsoft.AspNetCore.SignalR;
using System.Net.Http;
using System.Net;

namespace GsHoangAnh.Api
{
    public class Startup
    {
        private IConfiguration configuration;
        private IWebHostEnvironment env;
        public Startup(IConfiguration configuration, IWebHostEnvironment env)
        {
            this.configuration = configuration;
            this.env = env;
        }


        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            // If using Kestrel:
            services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(options =>
            {
                options.AllowSynchronousIO = true;
            });

            // If using IIS:
            services.Configure<IISServerOptions>(options =>
            {
                options.AllowSynchronousIO = true;
            });
            //2021-10-25
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    builder =>
                            {
                                builder.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
                                builder.CommandTimeout(120);
                            }
                    ));

            IdentityBuilder builder = services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Password settings
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                // User settings
                //options.User.RequireUniqueEmail = true;
                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 13;
            });
            builder = new IdentityBuilder(builder.UserType, typeof(Role), builder.Services);
            builder
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders()
                .AddUserStore<UserStore<ApplicationUser, Role, ApplicationDbContext, int, IdentityUserClaim<int>, UserRole, IdentityUserLogin<int>, IdentityUserToken<int>, IdentityRoleClaim<int>>>()
                .AddRoleStore<RoleStore<Role, ApplicationDbContext, int, UserRole, IdentityRoleClaim<int>>>()
                .AddRoleValidator<RoleValidator<Role>>()
                .AddRoleManager<RoleManager<Role>>()
                .AddSignInManager<SignInManager<ApplicationUser>>();

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("Chỉ thiên hạ mới trầm trồ, còn ta thì không."));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.SaveToken = true;
                    options.RequireHttpsMetadata = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = signingKey,
                        ValidateIssuer = true,
                        ValidIssuer = "GS",
                        ValidateAudience = true,
                        ValidAudience = "GS",
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            if (context.Request.Query.TryGetValue("access_token", out StringValues token))
                            {
                                context.Token = token;
                            }

                            return Task.CompletedTask;
                        }
                    };
                });
            services.AddCors();

            services.AddMemoryCache();

            if (env.IsDevelopment())
            {
                services.AddHttpsRedirection(options =>
                {
                    options.HttpsPort = 5001;
                });
            }
            services.AddControllers(options => options.SuppressOutputFormatterBuffering = true);


            services.AddSignalR(hubOptions =>
            {
                hubOptions.MaximumReceiveMessageSize = 32768;
                // Giữ kết nối lâu hơn, tránh server đóng kết nối sớm
                hubOptions.KeepAliveInterval = TimeSpan.FromMinutes(1);  // gửi ping 1 phút 1 lần (mặc định 15s)
                hubOptions.ClientTimeoutInterval = TimeSpan.FromMinutes(2); // client timeout sau 2 phút (mặc định 30s)
            }).AddJsonProtocol(options =>
                {
                    options.PayloadSerializerOptions.WriteIndented = false;
                });

            services.AddMvc()
            .AddNewtonsoftJson(options =>
                   options.SerializerSettings.ContractResolver =
                      new CamelCasePropertyNamesContractResolver());
            services.AddControllersWithViews(options => options.EnableEndpointRouting = false);
            //services.AddMvc(options => options.EnableEndpointRouting = false);
            services.AddControllersWithViews(); // enable endpoint routing mặc định
            services.AddRazorPages();
            //services.AddMvc();

            services.AddAuthorization(options =>
           {
               options.AddPolicy("GsCheckCap", policy =>
                  policy.Requirements.Add(new GsCapAuthorizationRequirement()));

               options.AddPolicy("GsLicense", policy =>
                  policy.Requirements.Add(new GsLicenseRequirement()));
           });

            // configuration
            services.Configure<AppSettings>(configuration);

            // background services.
            services.AddHostedService<Services.BackgroundService>();

            //singleton services
            services.AddSingleton<CancellationTokenSourceProvider>();
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

            // scoped services 
            services.AddScoped<FhsNoteService>();
            services.AddScoped<FirebaseService>();
            services.AddScoped<LicenseService>();
            services.AddScoped<MultiSiteAccessor>();
            services.AddScoped<CommonService>();
            services.AddScoped<OptionService>();
            services.AddScoped<UploadService>();
            services.AddScoped<ConnectServerService>();
            services.AddScoped<SyncNotifyService>();
            services.AddScoped<MessageService>();
            services.AddSingleton<IUserIdProvider, NameUserIdProvider>();


            //permission handle
            services.AddScoped<IAuthorizationHandler, GsCapAuthorizationHandler>();
            services.AddScoped<IAuthorizationHandler, GsLicenseHandler>();

            // HttpClient cho gửi FCM qua endpoint fhs-vn.web.app
            services.AddHttpClient("FcmRelay")
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    MaxConnectionsPerServer = 100,                          // tăng số kết nối song song tới 1 host
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                    UseCookies = false
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(10));             // vòng đời handler trong pool
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILoggerFactory loggerFactory)
        {

            // if (env.IsDevelopment())
            // {
            //     app.UseDeveloperExceptionPage();
            // }

            // app.UseHttpsRedirection();

            // app.UseRouting();

            // app.UseAuthorization();

            // app.UseEndpoints(endpoints =>
            // {
            //     endpoints.MapControllers();
            // });

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            if (!env.IsProduction())
            {
                app.UseDeveloperExceptionPage();
                //app.UseDatabaseErrorPage();
            }
            else
            {
                var debug = configuration.GetValue<bool>("Debug", false);
                if (debug)
                {
                    app.UseDeveloperExceptionPage();
                    //app.UseDatabaseErrorPage();
                }
                else
                {
                    app.UseExceptionHandler("/Home/Error");
                }
            }
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseRouting();

            app.UseForwardedHeaders(new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            });

            app.UseCors(options =>
            {
                options.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            });
            //app.UseCors("default");

            app.UseAuthentication();
            app.UseAuthorization();


            // app.UseSignalR(routes =>
            // {
            //     routes.MapHub<MessageHub>("/messagehub");
            // });



            if (env.IsDevelopment())
            {
                var os = System.Runtime.InteropServices.RuntimeInformation.OSDescription.ToLower();
                if (!os.Contains("linux"))
                {
                    var BundleAnalyzer = configuration.GetValue<bool>("BundleAnalyzer", false);
                    try
                    {
                        // app.UseWebpackDevMiddleware(new WebpackDevMiddlewareOptions
                        // {
                        //     HotModuleReplacement = true,
                        //     ReactHotModuleReplacement = true,
                        //     ConfigFile = BundleAnalyzer ? "WebPackConfigs/webpack.config.stats.js" : "WebPackConfigs/webpack.config.js",
                        // });
                    }
                    catch (Exception eh)
                    {
                        var mess = eh.Message;
                    }
                    app.UseHttpsRedirection();
                }
            }

            app.UseEndpoints(endpoints =>
                       {
                           endpoints.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
                           //    endpoints.MapControllerRoute(
                           //        name: "default",
                           //        pattern: "{controller}/{action=Index}/{id?}");

                           endpoints.MapControllerRoute(
                              name: "token",
                              pattern: "token",
                              defaults: new { controller = "token", action = "generate" });
                           // ✅ Quan trọng: Map SignalR Hub ở đây với auth
                           endpoints.MapHub<MessageHub>("/messagehub").RequireAuthorization(); // bắt buộc xác thực JWT
                       });

            app.UseSpa(spa =>
            {
                spa.Options.SourcePath = "ClientApp";

                if (env.IsDevelopment())
                {
                    spa.Options.StartupTimeout = TimeSpan.FromSeconds(300);
                    //spa.UseReactDevelopmentServer(npmScript: "start");

                    //spa.UseProxyToSpaDevelopmentServer("http://localhost:3000");
                }
                if (env.IsProduction())
                {
                    spa.Options.StartupTimeout = TimeSpan.FromSeconds(300);
                    // spa.UseReactDevelopmentServer(npmScript: "start");
                }
            });
        }
    }
}
