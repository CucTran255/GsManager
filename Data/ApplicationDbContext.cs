using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api.Data
{

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, Role, int, IdentityUserClaim<int>, UserRole, IdentityUserLogin<int>, IdentityRoleClaim<int>, IdentityUserToken<int>>
    {
        private string _connectionString;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, MultiSiteAccessor multisiteAccessor) : base(options)
        {
            if (multisiteAccessor != null)
            {
                _connectionString = multisiteAccessor.GetConnection();
            }
        }
        // public class ApplicationDbContext : DbContext {
        // public ApplicationDbContext (DbContextOptions<ApplicationDbContext> options) : base (options) { }

        public string connectionString
        {
            get
            {
                return _connectionString;
            }
        }

        public bool IsConnectionOk()
        {
            try
            {
                this.Database.OpenConnection();
                this.Database.CloseConnection();
                return true;
            }
            catch
            {
                return false;
            }
        }

        // public static ApplicationDbContext Create(MultiSiteAccessor multisiteAccessor)
        // {
        //     var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
        //     return new ApplicationDbContext(builder.Options, multisiteAccessor);
        // }

        // public static ApplicationDbContext Create(string _connectionString)
        // {
        //     var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
        //     //builder.UseNpgsql(_connectionString);
        //     return new ApplicationDbContext(builder.Options, null);
        // }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!string.IsNullOrWhiteSpace(_connectionString))
            {
                //  optionsBuilder.UseNpgsql(_connectionString);
            }

            optionsBuilder.EnableSensitiveDataLogging();
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            //========================================================================
            // Tên bảng cho các bảng identity
            builder.Entity<ApplicationUser>().ToTable("Users");
            builder.Entity<Role>().ToTable("Roles");
            builder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
            builder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");
            builder.Entity<UserRole>().ToTable("UserRoles");
            builder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
            builder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");

            //========================================================================
            // Tên bảng cho các bảng không được khai báo DbSet (bảng phụ)
            builder.Entity<NotificationUser>().ToTable("NotificationUsers");

            //========================================================================
            // Liên kết bảng identity

            builder.Entity<ApplicationUser>()
                .HasMany(e => e.Claims)
                .WithOne()
                .HasForeignKey(e => e.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ApplicationUser>()
                .HasMany(e => e.Logins)
                .WithOne()
                .HasForeignKey(e => e.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ApplicationUser>()
                .HasMany(e => e.Roles)
                .WithOne(e => e.User)
                .HasPrincipalKey(e => e.Id)
                .HasForeignKey(e => e.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Role>()
                .HasMany(e => e.Claims)
                .WithOne()
                .HasForeignKey(e => e.RoleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Role>()
                .HasMany(e => e.Users)
                .WithOne(e => e.Role)
                .HasPrincipalKey(e => e.Id)
                .HasForeignKey(e => e.RoleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // builder.Entity<HrEdu10User>()
            //     .HasKey(u => u.Code);

            // builder.Entity<HrEdu10User>()
            //     .HasOne(u => u.HrEdu10)
            //     .WithOne(h => h.Users)
            //     .HasForeignKey<HrEdu10User>(u => u.Code)
            //     .OnDelete(DeleteBehavior.Cascade);  // hoặc .Restrict nếu không muốn xóa lan

            // builder.Entity<ApplicationUser>()
            //     .HasMany(e => e.Healths)
            //     .WithOne(e => e.User)
            //     .HasPrincipalKey(e => e.Id)
            //     .HasForeignKey(e => e.UserId)
            //     .IsRequired()
            //     .OnDelete(DeleteBehavior.Cascade);

            // // Cấu hình quan hệ giữa WelfareCheck và DepartmentCheck
            // builder.Entity<WelfareCheck>()
            //     .HasOne(wc => wc.DepartmentCheck)
            //     .WithMany(d => d.WelfareChecks)
            //     .HasForeignKey(wc => wc.DepartmentCheckId)
            //     .OnDelete(DeleteBehavior.NoAction);

            // // Cấu hình quan hệ giữa WelfareCheck và DepartmentInspected
            // builder.Entity<WelfareCheck>()
            //     .HasOne(wc => wc.DepartmentInspected)
            //     .WithMany(d => d.WelfareChecksInspected)
            //     .HasForeignKey(wc => wc.DepartmentInspectedId)
            //     .OnDelete(DeleteBehavior.NoAction);

            // builder.Entity<WelfareCheck>()
            // .HasOne(d => d.DepartmentInspected)
            // .WithMany(d=>d.WelfareCheckLists)
            // .HasForeignKey(d => d.WelfareCheckCode)
            // .OnDelete(DeleteBehavior.NoAction); 
            // // Cấu hình mối quan hệ giữa Customer và Place thông qua PlaceCode
            // builder.Entity<Customer>()
            //     .HasOne(c => c.Place)
            //     .WithMany()
            //     .HasForeignKey(c => c.PlaceCode)
            //     .OnDelete(DeleteBehavior.Restrict); // Điều chỉnh hành vi xóa nếu cần thiết

            //========================================================================
            // Khai báo liên kết đối với các bảng không có thuộc tính liên kết

            builder.Entity<ApplicationUser>()
                .HasMany<Notification>().WithOne(e => e.Creator)
                .OnDelete(DeleteBehavior.NoAction);



            //========================================================================
            // Khai báo khóa chính các bảng trung gian
            builder.Entity<NotificationUser>()
                .HasKey(e => new { e.NotificationId, e.UserId });




            //========================================================================
            //Khai báo khóa đôi cho 1 table

            builder.Entity<FoodSync>()
            .HasKey(f => new { f.LogTime, f.CardNo }); // Tạo khóa kết hợp cho LogTime và CardNo

            //     builder.Entity<FoodOrderDetail>()
            //    .HasKey(e => new { e.FoodId, e.FoodOrder });

            // builder.Entity<WelfareCheckList>()
            //           .HasKey(e => new { e.WelfareCheckCode, e.WelfareListId });

            // builder.Entity<ElectricalList>()
            // .HasKey(e => new { e.ElectricalCheckCode, e.ElectricalDataId });
            //========================================================================
            // Khai báo xóa lan truyền
            builder.Entity<Department>().HasMany(c => c.Roles).WithOne(c => c.Department).OnDelete(DeleteBehavior.Restrict);
            //builder.Entity<PositionDetail>().HasOne(c => c.User).OnDelete(DeleteBehavior.Cascade);
            // // Khai báo SetNull khi xóa
            // builder.Entity<Role> ().HasMany (c => c.Childs).WithOne (c => c.Parent).OnDelete (DeleteBehavior.SetNull);
            builder.Entity<FoodOrderDetail>()
                .HasOne(d => d.FoodOrder)
                .WithMany(o => o.Details)
                .HasForeignKey(d => d.OrderCode)
                .IsRequired()  // Không được NULL
                .OnDelete(DeleteBehavior.Cascade); // Xóa Order thì xóa luôn Detail

            //========================================================================
            // Không dùng khóa
            //builder.Entity<DeliverError>().HasNoKey();
        }

        public DbSet<Department> Departments { get; set; }
        public DbSet<Option> Options { get; set; }
        public DbSet<Log> Logs { get; set; }
        public DbSet<Device> Devices { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationUser> NotificationUsers { get; set; }
        public DbSet<Attachment> Attachments { get; set; }
        public DbSet<YourUser> YourUsers { get; set; } //20241001 (hoanganh)

        // //old api
        // public DbSet<WelfareCheck> WelfareChecks { get; set; }
        // public DbSet<WelfareCheckType> WelfareCheckTypes { get; set; }
        // public DbSet<WelfareCheckList> WelfareCheckLists { get; set; }
        // public DbSet<WelfareList> WelfareLists { get; set; }
        // //20231021
        // public DbSet<ERoomData> ERoomData { get; set; }
        // public DbSet<ElectricalData> ElectricalData { get; set; }
        // public DbSet<ElectricalCheck> ElectricalChecks { get; set; }
        // public DbSet<ElectricalList> ElectricalLists { get; set; }
        //public DbSet<WelfareDepartment> WelfareDepartment {get;set;}

        //20231227
        public DbSet<UserFormosa> UserFormosa { get; set; }
        public DbSet<DepartFormosa> DepartFormosa { get; set; }
        public DbSet<ManagerSend> ManagerSends { get; set; }
        public DbSet<ManagerReceive> ManagerReceives { get; set; }
        public DbSet<ManagerInternal> ManagerInternals { get; set; }
        public DbSet<ManagerLog> ManagerLogs { get; set; }
        public DbSet<ManagerDepartment> ManagerDepartments { get; set; }
        //food api

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Place> Places { get; set; }
        public DbSet<Food> Foods { get; set; }

        public DbSet<FoodDay> FoodDays { get; set; }
        public DbSet<FoodOrder> FoodOrders { get; set; }
        public DbSet<FoodOrderDetail> FoodOrderDetails { get; set; }
        public DbSet<FoodLog> FoodLogs { get; set; }
        public DbSet<FoodSupplier> FoodSuppliers { get; set; }

        public DbSet<FoodSync> FoodSyncs { get; set; }

        public DbSet<FoodParty> FoodParties { get; set; }
        public DbSet<FoodPartyMenu> FoodPartyMenus { get; set; }
        public DbSet<FoodPartyOrder> FoodPartyOrders { get; set; }

        //CEMS
        public DbSet<CemsFactory> CemsFactories { get; set; }
        public DbSet<CemsCheckTemp> CemsCheckTemps { get; set; }
        public DbSet<CemsCheck> CemsChecks { get; set; }
        public DbSet<CemsCheckList> CemsCheckLists { get; set; }

        //報案
        //public DbSet<IncidentReport> IncidentReports { get; set; } //thay thế bên options
        public DbSet<IncidentRpCheck> IncidentRpChecks { get; set; }

        //other
        public DbSet<Wedding> Weddings { get; set; }

        public DbSet<Lucky> Luckies {get;set;}

        //HR
        public DbSet<HrCard> HrCards { get; set; }

        //HR 202505
        public DbSet<HrEdu10> HrEdu10s { get; set; }
        public DbSet<HrEdu10Detail> HrEdu10Details { get; set; }

        //Manager Vehicle
        public DbSet<MgVehicle> MgVehicles { get; set; }
        public DbSet<MgVehicleIncident> MgVehicleIncidents { get; set; }

        public DbSet<MnEntryAlert> MnEntryAlerts { get; set; }
    }
}