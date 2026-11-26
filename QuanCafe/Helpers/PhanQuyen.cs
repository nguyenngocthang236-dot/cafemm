using System.Collections.Concurrent;

namespace QuanCafe.Helpers;

/// <summary>
/// Hai vai trò đăng nhập của hệ thống. Khách hàng (quét QR tại bàn) KHÔNG đăng nhập và không có vai trò nào,
/// nên không vào được trang Dashboard, các API quản lý hay trang doanh thu / mã QR bàn.
/// </summary>
public static class VaiTro
{
    /// <summary>Quản lý: cập nhật thực đơn, combo, quảng cáo, sale, nhập / giảm kho... (không có Quản lý đơn hàng).</summary>
    public const string Admin = "Admin";

    /// <summary>Nhân viên: Quản lý đơn hàng + một số tác vụ chỉ xem / vận hành (không sửa thực đơn, không chỉnh kho).</summary>
    public const string NhanVien = "NhanVien";

    /// <summary>Dùng cho [Authorize(Roles = ...)] khi cả hai vai trò đều được vào.</summary>
    public const string AdminHoacNhanVien = Admin + "," + NhanVien;
}

/// <summary>Thông tin tài khoản khởi tạo lần đầu từ appsettings.json.</summary>
public sealed class TaiKhoanDangNhap
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";
}

/// <summary>
/// Cấu hình khởi tạo hai tài khoản cũ. Sau khi có bảng tài khoản,
/// đổi mật khẩu trong Dashboard; sửa appsettings không thay đổi tài khoản đã lưu.
/// </summary>
public sealed class TaiKhoanOptions
{
    public const string TenMuc = "TaiKhoan";

    public TaiKhoanDangNhap Admin { get; set; } = new TaiKhoanDangNhap { TenDangNhap = "ADMIN", MatKhau = "nhombinhminh" };
    public TaiKhoanDangNhap NhanVien { get; set; } = new TaiKhoanDangNhap { TenDangNhap = "NHANVIEN", MatKhau = "nhanvien123" };
}

/// <summary>
/// Chặn dò mật khẩu: sai 5 lần liên tiếp (cùng địa chỉ IP, cùng lối đăng nhập) thì khóa 1 phút.
/// Lưu trong bộ nhớ nên khởi động lại ứng dụng là xóa sạch.
/// </summary>
public sealed class DangNhapGioiHan
{
    private const int SoLanSaiToiDa = 5;
    private static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(1);

    private sealed class MucTheoDoi
    {
        public int SoLanSai;
        public DateTime KhoaDenUtc = DateTime.MinValue;
    }

    private readonly ConcurrentDictionary<string, MucTheoDoi> _theoDoi = new();

    public bool DangBiKhoa(string khoa, out int soGiayConLai)
    {
        soGiayConLai = 0;
        if (!_theoDoi.TryGetValue(khoa, out var muc)) return false;

        lock (muc)
        {
            var conLai = muc.KhoaDenUtc - DateTime.UtcNow;
            if (conLai <= TimeSpan.Zero) return false;
            soGiayConLai = (int)Math.Ceiling(conLai.TotalSeconds);
            return true;
        }
    }

    public void GhiNhanSai(string khoa)
    {
        var muc = _theoDoi.GetOrAdd(khoa, _ => new MucTheoDoi());
        lock (muc)
        {
            muc.SoLanSai++;
            if (muc.SoLanSai >= SoLanSaiToiDa)
            {
                muc.KhoaDenUtc = DateTime.UtcNow + ThoiGianKhoa;
                muc.SoLanSai = 0;
            }
        }
    }

    public void XoaTheoDoi(string khoa) => _theoDoi.TryRemove(khoa, out _);
}
