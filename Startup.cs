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
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Serialization;
using GsHoangAnh.Api.Hubs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Redsand.Site.Services;
using Microsoft.AspNetCore.SignalR;
using System.Net;
using System.Net.Http;

namespace GsHoangAnh.Api
{
    public class Startup
    {
        private readonly IConfiguration configuration;
        private readonly IWebHostEnvironment env;

        public Startup(IConfiguration configuration, IWebHostEnvironment env)
        {
            this.configuration = configuration;
            this.env = env;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            // Kestrel/IIS sync IO (giữ theo code cũ)
            services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(o => o.AllowSynchronousIO = true);
            services.Configure<IISServerOptions>(o => o.AllowSynchronousIO = true);

            // DB
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    builder =>
                    {
                        builder.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
                        builder.CommandTimeout(120);
                    }));

            // Identity
            IdentityBuilder builder = services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 13;
            });
            builder = new IdentityBuilder(builder.UserType, typeof(Role), builder.Services);
            builder
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders()
                .AddUserStore<UserStore<ApplicationUser, Role, ApplicationDbContext, int,
                    IdentityUserClaim<int>, UserRole, IdentityUserLogin<int>, IdentityUserToken<int>, IdentityRoleClaim<int>>>()
                .AddRoleStore<RoleStore<Role, ApplicationDbContext, int, UserRole, IdentityRoleClaim<int>>>()
                .AddRoleValidator<RoleValidator<Role>>()
                .AddRoleManager<RoleManager<Role>>()
                .AddSignInManager<SignInManager<ApplicationUser>>();

            // JWT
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
                                context.Token = token;
                            return Task.CompletedTask;
                        }
                    };
                });

            services.AddCors();
            services.AddMemoryCache();

            if (env.IsDevelopment())
            {
                services.AddHttpsRedirection(o => o.HttpsPort = 5001);
            }

            services.AddControllers(o => o.SuppressOutputFormatterBuffering = true);

            services.AddSignalR(hubOptions =>
            {
                hubOptions.MaximumReceiveMessageSize = 32768;
                hubOptions.KeepAliveInterval = TimeSpan.FromMinutes(1);
                hubOptions.ClientTimeoutInterval = TimeSpan.FromMinutes(2);
            })
            .AddJsonProtocol(options => { options.PayloadSerializerOptions.WriteIndented = false; });

            services.AddMvc()
                .AddNewtonsoftJson(options =>
                    options.SerializerSettings.ContractResolver =
                        new CamelCasePropertyNamesContractResolver());
            services.AddControllersWithViews(options => options.EnableEndpointRouting = false);
            services.AddControllersWithViews();
            services.AddRazorPages();

            // Authorization
            services.AddAuthorization(options =>
            {
                options.AddPolicy("GsCheckCap", policy => policy.Requirements.Add(new GsCapAuthorizationRequirement()));
                options.AddPolicy("GsLicense", policy => policy.Requirements.Add(new GsLicenseRequirement()));
            });

            // Bind AppSettings (nếu bạn dùng ở nơi khác)
            services.Configure<AppSettings>(configuration);

            // Bind FirebaseConfig từ appsettings.json
            // services.Configure<GsHoangAnh.Api.Services.FirebaseConfig>(
            //     configuration.GetSection("FirebaseConfig"));

            // Background hosted service
            services.AddHostedService<GsHoangAnh.Api.Services.BackgroundService>();

            // Singletons & scoped
            services.AddSingleton<CancellationTokenSourceProvider>();
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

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

            services.AddScoped<IAuthorizationHandler, GsCapAuthorizationHandler>();
            services.AddScoped<IAuthorizationHandler, GsLicenseHandler>();

            // HttpClient dùng cho gửi FCM
            // services.AddHttpClient("FcmRelay")
            //     .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            //     {
            //         MaxConnectionsPerServer = 100,
            //         PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            //         AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            //         UseCookies = false
            //     })
            //     .SetHandlerLifetime(TimeSpan.FromMinutes(10));

            services.AddHttpClient("FcmRelay")
                    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                    {
                        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
                        MaxConnectionsPerServer = 100,              // đủ lưu lượng
                        AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
                        ConnectTimeout = TimeSpan.FromSeconds(10),  // rút ngắn connect-timeout
                                                                    // SslOptions = new SslClientAuthenticationOptions { EnabledSslProtocols = SslProtocols.Tls12 } // nếu máy chủ cũ
                    })
                    .SetHandlerLifetime(TimeSpan.FromMinutes(10));
            services.AddHttpClient();  // client mặc định (dùng cho FCM v1)
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILoggerFactory loggerFactory)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseHsts();
            }

            if (!env.IsProduction())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                var debug = configuration.GetValue<bool>("Debug", false);
                if (debug) app.UseDeveloperExceptionPage();
                else app.UseExceptionHandler("/Home/Error");
            }

            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseRouting();

            app.UseForwardedHeaders(new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            });

            app.UseCors(o => o.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

            app.UseAuthentication();
            app.UseAuthorization();

            if (env.IsDevelopment())
            {
                var os = System.Runtime.InteropServices.RuntimeInformation.OSDescription.ToLower();
                if (!os.Contains("linux"))
                {
                    try { app.UseHttpsRedirection(); } catch { }
                }
            }

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapControllerRoute(
                    name: "token",
                    pattern: "token",
                    defaults: new { controller = "token", action = "generate" });

                // SignalR (yêu cầu JWT)
                endpoints.MapHub<MessageHub>("/messagehub").RequireAuthorization();
            });

            app.UseSpa(spa =>
            {
                spa.Options.SourcePath = "ClientApp";
                if (env.IsDevelopment() || env.IsProduction())
                {
                    spa.Options.StartupTimeout = TimeSpan.FromSeconds(300);
                }
            });
        }
    }
}
