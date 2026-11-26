using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.Helpers;
using QuanCafe.Models;

namespace QuanCafe.Controllers;

[Authorize(Roles = VaiTro.AdminHoacNhanVien)]
[Route("api/tai-khoan")]
[AutoValidateAntiforgeryToken]
public sealed class TaiKhoanController(AppDbContext db, TaiKhoanService accounts, DangNhapGioiHan limits, ILogger<TaiKhoanController> logger) : Controller
{
    private IActionResult Loi(string loi) => BadRequest(new { loi });
    private Task<TaiKhoanHeThong?> HienTai()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return Task.FromResult<TaiKhoanHeThong?>(null);
        return db.TaiKhoanHeThongs.SingleOrDefaultAsync(x => x.Id == id);
    }

    private string? KiemTraMoi(string? matKhauMoi, string? xacNhan)
    {
        if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 8 || matKhauMoi.Length > 100)
            return "Mật khẩu mới phải có từ 8 đến 100 ký tự.";
        if (matKhauMoi != xacNhan) return "Xác nhận mật khẩu mới không khớp.";
        return null;
    }

    private string? XacNhanCu(TaiKhoanHeThong tk, string? matKhauCu)
    {
        var key = "doi-mk|" + tk.Id;
        if (limits.DangBiKhoa(key, out var giay)) return $"Thử lại sau {giay} giây vì đã nhập sai nhiều lần.";
        if (!accounts.Khop(tk, matKhauCu))
        {
            limits.GhiNhanSai(key);
            return "Mật khẩu hiện tại không đúng.";
        }
        limits.XoaTheoDoi(key);
        return null;
    }

    [HttpGet("nhan-vien"), Authorize(Roles = VaiTro.Admin)]
    public async Task<IActionResult> DanhSach()
    {
        var list = await db.TaiKhoanHeThongs.AsNoTracking().Where(x => x.VaiTro == VaiTro.NhanVien)
            .OrderBy(x => x.TenDangNhap).Select(x => new { id = x.Id, ten = x.TenDangNhap }).ToListAsync();
        return Ok(list);
    }

    [HttpPost("tao-nhan-vien"), Authorize(Roles = VaiTro.Admin)]
    public async Task<IActionResult> TaoNhanVien([FromForm] string? tenDangNhap, [FromForm] string? matKhauMoi, [FromForm] string? xacNhan)
    {
        var ten = (tenDangNhap ?? "").Trim();
        if (!Regex.IsMatch(ten, @"\A[A-Za-z0-9_.-]{3,50}\z"))
            return Loi("Tên đăng nhập phải có 3–50 ký tự: chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.");
        if (KiemTraMoi(matKhauMoi, xacNhan) is string loi) return Loi(loi);
        var chuan = TaiKhoanService.Chuan(ten);
        if (await db.TaiKhoanHeThongs.AnyAsync(x => x.TenChuan == chuan)) return Loi("Tên đăng nhập đã tồn tại.");
        accounts.Tao(ten, VaiTro.NhanVien, matKhauMoi!);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Không tạo được tài khoản nhân viên.");
            return Loi("Không lưu được tài khoản; tên có thể đã tồn tại hoặc database có lỗi.");
        }
        return Ok(new { thongBao = "Đã tạo tài khoản nhân viên. Có thể đăng nhập ngay." });
    }

    [HttpPost("dat-lai-nhan-vien"), Authorize(Roles = VaiTro.Admin)]
    public async Task<IActionResult> DatLaiNhanVien([FromForm] int idNhanVien, [FromForm] string? matKhauCu, [FromForm] string? matKhauMoi, [FromForm] string? xacNhan)
    {
        if (KiemTraMoi(matKhauMoi, xacNhan) is string loi) return Loi(loi);
        var admin = await HienTai();
        if (admin == null || admin.VaiTro != VaiTro.Admin) return Unauthorized(new { loi = "Hãy đăng nhập lại." });
        if (XacNhanCu(admin, matKhauCu) is string loiCu) return Loi(loiCu);
        var nv = await db.TaiKhoanHeThongs.SingleOrDefaultAsync(x => x.Id == idNhanVien && x.VaiTro == VaiTro.NhanVien);
        if (nv == null) return Loi("Không tìm thấy tài khoản nhân viên.");
        if (accounts.Khop(nv, matKhauMoi)) return Loi("Mật khẩu mới phải khác mật khẩu hiện tại của nhân viên.");
        accounts.DatMatKhau(nv, matKhauMoi!);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { logger.LogWarning(ex, "Không đặt lại được mật khẩu."); return Loi("Không lưu được mật khẩu. Hãy tải lại và thử lại."); }
        return Ok(new { thongBao = "Đã đổi mật khẩu nhân viên. Nhân viên cần đăng nhập lại." });
    }

    [HttpPost("doi-mat-khau")]
    public async Task<IActionResult> DoiMatKhau([FromForm] string? matKhauCu, [FromForm] string? matKhauMoi, [FromForm] string? xacNhan)
    {
        if (KiemTraMoi(matKhauMoi, xacNhan) is string loi) return Loi(loi);
        var tk = await HienTai();
        if (tk == null) return Unauthorized(new { loi = "Hãy đăng nhập lại." });
        if (XacNhanCu(tk, matKhauCu) is string loiCu) return Loi(loiCu);
        if (accounts.Khop(tk, matKhauMoi)) return Loi("Mật khẩu mới phải khác mật khẩu cũ.");
        accounts.DatMatKhau(tk, matKhauMoi!);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { logger.LogWarning(ex, "Không đổi được mật khẩu."); return Loi("Không lưu được mật khẩu. Hãy tải lại và thử lại."); }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { thongBao = "Đã đổi mật khẩu. Hãy đăng nhập lại bằng mật khẩu mới.", dangNhap = tk.VaiTro == VaiTro.Admin ? DangNhapController.DuongDanQuanLy : DangNhapController.DuongDanNhanVien });
    }
}
