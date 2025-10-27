using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình DbContext
builder.Services.AddDbContext<HotelDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HotelConn")));

// Cấu hình MVC với anti-forgery cho POST
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Thiết lập xác thực bằng Cookie
builder.Services.AddAuthentication("app-cookie")
    .AddCookie("app-cookie", opt =>
    {
        opt.Cookie.Name = "hotelapp.auth";
        opt.LoginPath = "/Account/Login";
        opt.AccessDeniedPath = "/Account/AccessDenied";
        opt.SlidingExpiration = true;
        opt.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Khởi tạo dữ liệu ban đầu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

    // Tạo các loại tài khoản cơ bản
    if (!db.AccountTypes.Any())
    {
        using var tx = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] ON");

        db.AccountTypes.AddRange(
            new AccountType { AccountTypeId = 1, AccountTypeName = "Admin" },
            new AccountType { AccountTypeId = 2, AccountTypeName = "Customer" },
            new AccountType { AccountTypeId = 3, AccountTypeName = "Receptionist" }
        );
        db.SaveChanges();

        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] OFF");
        tx.Commit();
    }
    else
    {
        // Đảm bảo có AccountType cho Receptionist
        if (!db.AccountTypes.Any(at => at.AccountTypeId == 3))
        {
            using var tx = db.Database.BeginTransaction();
            db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] ON");
            
            db.AccountTypes.Add(new AccountType { AccountTypeId = 3, AccountTypeName = "Receptionist" });
            db.SaveChanges();
            
            db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] OFF");
            tx.Commit();
        }
    }

    // Tạo các trạng thái booking
    if (!db.BookingStatuses.Any())
    {
        using var tx = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [BookingStatuses] ON");

        db.BookingStatuses.AddRange(
            new BookingStatus { BookingStatusId = 1, StatusName = "Pending" },
            new BookingStatus { BookingStatusId = 2, StatusName = "Confirmed" },
            new BookingStatus { BookingStatusId = 3, StatusName = "Cancelled" },
            new BookingStatus { BookingStatusId = 4, StatusName = "Completed" }
        );
        db.SaveChanges();

        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [BookingStatuses] OFF");
        tx.Commit();
    }

    // Tạo tài khoản admin mặc định
    if (!db.Accounts.Any(a => a.Username == "admin"))
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
        db.Accounts.Add(new Account
        {
            Username = "admin",
            Password = hash,
            IsActive = true,
            AccountTypeId = 1
        });
        db.SaveChanges();
    }

    // Tạo tài khoản receptionist mặc định
    if (!db.Accounts.Any(a => a.Username == "receptionist"))
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("Receptionist@123");
        db.Accounts.Add(new Account
        {
            Username = "receptionist",
            Password = hash,
            IsActive = true,
            AccountTypeId = 3
        });
        db.SaveChanges();
    }

    // Tạo thông tin chi tiết cho receptionist
    if (!db.Receptionists.Any(r => r.Username == "receptionist"))
    {
        db.Receptionists.Add(new Receptionist
        {
            Username = "receptionist",
            FullName = "Nhân viên lễ tân",
            Phone = "0123456789",
            Email = "receptionist@hotel.com",
            Shift = "Ca sáng"
        });
        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseStatusCodePages();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
