using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuanCafe.Models;

namespace QuanCafe.Helpers;

public sealed class TaiKhoanService(AppDbContext db, IPasswordHasher<TaiKhoanHeThong> hasher)
{
    public static string Chuan(string? ten) => (ten ?? "").Trim().ToUpperInvariant();
    public Task<TaiKhoanHeThong?> TimAsync(string? ten, string vaiTro)
    {
        var chuan = Chuan(ten);
        return db.TaiKhoanHeThongs.SingleOrDefaultAsync(x => x.TenChuan == chuan && x.VaiTro == vaiTro);
    }
    public bool Khop(TaiKhoanHeThong tk, string? mk) =>
        !string.IsNullOrEmpty(mk) && mk.Length <= 100 &&
        hasher.VerifyHashedPassword(tk, tk.MatKhauHash, mk) != PasswordVerificationResult.Failed;

    public void DatMatKhau(TaiKhoanHeThong tk, string mk)
    {
        tk.MatKhauHash = hasher.HashPassword(tk, mk);
        tk.PhienBan = Guid.NewGuid();
    }

    public TaiKhoanHeThong Tao(string ten, string vaiTro, string mk)
    {
        var tk = new TaiKhoanHeThong { TenDangNhap = ten.Trim(), TenChuan = Chuan(ten), VaiTro = vaiTro };
        DatMatKhau(tk, mk);
        db.TaiKhoanHeThongs.Add(tk);
        return tk;
    }

    public static async Task KhoiTaoAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var svc = scope.ServiceProvider.GetRequiredService<TaiKhoanService>();
            var config = scope.ServiceProvider.GetRequiredService<IOptions<TaiKhoanOptions>>().Value;
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            var sql = await File.ReadAllTextAsync(Path.Combine(env.ContentRootPath, "Migrations", "AddTaiKhoan.sql"));
            // Bỏ qua DDL nếu bảng đã tồn tại, kể cả khi tài khoản SQL chỉ được quyền đọc/ghi.
            await db.Database.ExecuteSqlRawAsync(sql);
            foreach (var (role, initial) in new[] { (VaiTro.Admin, config.Admin), (VaiTro.NhanVien, config.NhanVien) })
            {
                if (await db.TaiKhoanHeThongs.AnyAsync(x => x.VaiTro == role)) continue;
                if (string.IsNullOrWhiteSpace(initial.TenDangNhap) || initial.TenDangNhap.Trim().Length > 50 ||
                    string.IsNullOrEmpty(initial.MatKhau) || initial.MatKhau.Length > 100)
                    throw new InvalidOperationException("Thiếu cấu hình tài khoản khởi tạo hợp lệ.");
                svc.Tao(initial.TenDangNhap, role, initial.MatKhau);
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không khởi tạo được tài khoản. Kiểm tra kết nối SQL và chạy Migrations/AddTaiKhoan.sql nếu thiếu quyền tạo bảng, rồi khởi động lại.");
        }
    }
}
