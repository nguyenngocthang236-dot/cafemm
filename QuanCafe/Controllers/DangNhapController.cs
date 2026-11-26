using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using QuanCafe.Models;
using QuanCafe.Helpers;
using QuanCafe.ViewModels;

namespace QuanCafe.Controllers;

/// <summary>
/// Đăng nhập / đăng xuất cho phía quán. Có HAI lối riêng theo vai trò:
///   /NhanVien/DangNhap  -> vai trò Nhân viên (Quản lý đơn hàng + vài tác vụ vận hành)
///   /QuanLy/DangNhap    -> vai trò Quản lý / ADMIN (thực đơn, combo, quảng cáo, sale, kho...)
/// Khách hàng không cần đăng nhập và không có đường dẫn nào dẫn tới các trang này.
/// Tài khoản lưu trong SQL Server; appsettings chỉ dùng khởi tạo lần đầu.
/// </summary>
public class DangNhapController : Controller
{
    public const string DuongDanNhanVien = "/NhanVien/DangNhap";
    public const string DuongDanQuanLy = "/QuanLy/DangNhap";
    public const string TrangSauDangNhap = "/Menu/Dashboard";

    private readonly TaiKhoanService _taiKhoan;
    private readonly DangNhapGioiHan _gioiHan;
    private readonly ILogger<DangNhapController> _logger;

    public DangNhapController(TaiKhoanService taiKhoan, DangNhapGioiHan gioiHan, ILogger<DangNhapController> logger)
    {
        _taiKhoan = taiKhoan;
        _gioiHan = gioiHan;
        _logger = logger;
    }

    // GET /DangNhap  -> đưa về lối của nhân viên (đường dẫn ngắn dễ nhớ)
    [HttpGet("DangNhap")]
    public IActionResult Chung(string? returnUrl) =>
        Redirect(DuongDanNhanVien + (string.IsNullOrEmpty(returnUrl) ? "" : "?returnUrl=" + Uri.EscapeDataString(returnUrl)));

    // ---------- Lối Nhân viên ----------
    [HttpGet("NhanVien/DangNhap")]
    public IActionResult TrangNhanVien(string? returnUrl) => HienTrang(VaiTro.NhanVien, returnUrl);

    [HttpPost("NhanVien/DangNhap"), ValidateAntiForgeryToken]
    public Task<IActionResult> XuLyNhanVien(DangNhapViewModel form) => XuLyDangNhap(VaiTro.NhanVien, form);

    // ---------- Lối Quản lý (ADMIN) ----------
    [HttpGet("QuanLy/DangNhap")]
    public IActionResult TrangQuanLy(string? returnUrl) => HienTrang(VaiTro.Admin, returnUrl);

    [HttpPost("QuanLy/DangNhap"), ValidateAntiForgeryToken]
    public Task<IActionResult> XuLyQuanLy(DangNhapViewModel form) => XuLyDangNhap(VaiTro.Admin, form);

    // ---------- Đăng xuất (nút "Đăng xuất" trên Dashboard gọi bằng fetch) ----------
    [HttpPost("DangXuat")]
    public async Task<IActionResult> DangXuat()
    {
        var laAdmin = User.IsInRole(VaiTro.Admin);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { ok = true, dangNhap = laAdmin ? DuongDanQuanLy : DuongDanNhanVien });
    }

    // =====================================================================================

    private IActionResult HienTrang(string vaiTro, string? returnUrl)
    {
        // Đã đăng nhập đúng vai trò rồi thì vào thẳng Dashboard, không bắt nhập lại.
        if (User.Identity?.IsAuthenticated == true && User.IsInRole(vaiTro))
            return Redirect(DuongDanSauDangNhap(returnUrl));

        return View("Index", new DangNhapViewModel { VaiTro = vaiTro, ReturnUrl = ChiNhanNoiBo(returnUrl) });
    }

    private async Task<IActionResult> XuLyDangNhap(string vaiTro, DangNhapViewModel form)
    {
        var khoa = vaiTro + "|" + (HttpContext.Connection.RemoteIpAddress?.ToString() ?? "?");

        form.VaiTro = vaiTro;
        form.ReturnUrl = ChiNhanNoiBo(form.ReturnUrl);

        if (_gioiHan.DangBiKhoa(khoa, out var soGiay))
        {
            form.MatKhau = null;
            form.Loi = $"Bạn đã nhập sai quá nhiều lần. Vui lòng thử lại sau {soGiay} giây.";
            return View("Index", form);
        }

        TaiKhoanHeThong? taiKhoan;
        try
        {
            taiKhoan = await _taiKhoan.TimAsync(form.TenDangNhap, vaiTro);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không đọc được bảng tài khoản.");
            form.MatKhau = null;
            form.Loi = "Không kết nối được dữ liệu tài khoản. Kiểm tra SQL Server và chạy AddTaiKhoan.sql nếu cần.";
            return View("Index", form);
        }

        if (taiKhoan is null || !_taiKhoan.Khop(taiKhoan, form.MatKhau))
        {
            _gioiHan.GhiNhanSai(khoa);
            _logger.LogWarning("Đăng nhập sai ở lối {VaiTro} từ {Ip}", vaiTro, HttpContext.Connection.RemoteIpAddress);
            form.MatKhau = null;
            form.Loi = "Tên đăng nhập hoặc mật khẩu không đúng.";
            return View("Index", form);
        }

        _gioiHan.XoaTheoDoi(khoa);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, taiKhoan.TenDangNhap.Trim()),
            new Claim(ClaimTypes.Role, vaiTro),
            new Claim(ClaimTypes.NameIdentifier, taiKhoan.Id.ToString()),
            new Claim("tk_version", taiKhoan.PhienBan.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });

        return Redirect(DuongDanSauDangNhap(form.ReturnUrl));
    }

    /// <summary>Chỉ cho quay lại đường dẫn của chính website này (chặn mở trang lạ sau khi đăng nhập).</summary>
    private string? ChiNhanNoiBo(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;

    private string DuongDanSauDangNhap(string? returnUrl) => ChiNhanNoiBo(returnUrl) ?? TrangSauDangNhap;
}
