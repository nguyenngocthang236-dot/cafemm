using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanCafe.Controllers;
using QuanCafe.Helpers;
using QuanCafe.Models;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddCustomDrinkFeature(builder.Configuration); // tính năng Tự sáng tạo món uống (thư mục CustomDrink)
builder.Services.AddDistributedMemoryCache(); // bắt buộc phải có, Session cần cache để lưu dữ liệu
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(3);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ---------- Đăng nhập cho phía quán (Nhân viên / Quản lý) ----------
// Khách hàng KHÔNG đăng nhập. Hai lối đăng nhập riêng: /NhanVien/DangNhap và /QuanLy/DangNhap (xem Controllers/DangNhapController.cs).
// Mục TaiKhoan trong appsettings.json chỉ dùng để khởi tạo tài khoản cũ lần đầu.
builder.Services.Configure<TaiKhoanOptions>(builder.Configuration.GetSection(TaiKhoanOptions.TenMuc));
builder.Services.AddSingleton<DangNhapGioiHan>();
builder.Services.AddScoped<IPasswordHasher<TaiKhoanHeThong>, PasswordHasher<TaiKhoanHeThong>>();
builder.Services.AddScoped<TaiKhoanService>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "QuanCafe.DangNhap";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
        options.LoginPath = DangNhapController.DuongDanNhanVien;
        options.AccessDeniedPath = DangNhapController.DuongDanNhanVien;

        // Gọi API (đường dẫn /api/...) mà chưa đăng nhập / không đủ quyền: trả JSON 401 / 403 để trang quản lý báo lỗi dễ hiểu,
        // thay vì chuyển hướng sang trang đăng nhập (fetch sẽ nhận về cả trang HTML).
        // Vô hiệu hóa cookie cũ sau khi tài khoản được đổi/đặt lại mật khẩu.
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var principal = ctx.Principal;
            var valid = false;
            if (int.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) &&
                Guid.TryParse(principal?.FindFirst("tk_version")?.Value, out var version))
            {
                try
                {
                    var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    var tk = await db.TaiKhoanHeThongs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
                    valid = tk != null && tk.PhienBan == version && principal!.IsInRole(tk.VaiTro);
                }
                catch (Exception ex)
                {
                    ctx.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("TaiKhoan")
                        .LogError(ex, "Không xác thực được phiên tài khoản.");
                }
            }
            if (!valid)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
        options.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return ctx.Response.WriteAsJsonAsync(new { loi = "Phiên đăng nhập đã hết hạn. Hãy tải lại trang và đăng nhập lại." });
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return ctx.Response.WriteAsJsonAsync(new { loi = "Tài khoản của bạn không có quyền dùng chức năng này." });
            }
            ctx.Response.Redirect(DangNhapController.TrangSauDangNhap);
            return Task.CompletedTask;
        };
    });
var app = builder.Build() ;

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Bắt buộc có: MapStaticAssets() chỉ phục vụ file đã có từ lúc build, nên ảnh món vừa upload
// từ trang quản lý (ghi vào wwwroot/images/menu khi ứng dụng đang chạy) sẽ bị 404 nếu thiếu dòng này.
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Menu}/{action=Index}/{id?}")
    .WithStaticAssets();


// Tự tạo bảng / cột mới của bản v3 (combo, kho tiền, duyệt món tùy thích, đánh giá sao) nếu chưa có.
// Chạy lại nhiều lần vẫn an toàn; lỗi chỉ ghi log (xem Helpers/DatabaseUpgrade.cs).
await DatabaseUpgrade.RunAsync(app.Services, app.Logger);
await TaiKhoanService.KhoiTaoAsync(app.Services, app.Logger);

app.Run();
