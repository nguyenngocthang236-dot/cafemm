namespace QuanCafe.ViewModels;

/// <summary>Dữ liệu của trang đăng nhập (dùng chung cho lối Nhân viên và lối Quản lý).</summary>
public class DangNhapViewModel
{
    /// <summary>Vai trò của lối đăng nhập này (xem <see cref="QuanCafe.Helpers.VaiTro"/>). Do server đặt, không đọc từ form.</summary>
    public string VaiTro { get; set; } = QuanCafe.Helpers.VaiTro.NhanVien;

    public string? TenDangNhap { get; set; }
    public string? MatKhau { get; set; }

    /// <summary>Trang cần quay lại sau khi đăng nhập xong (chỉ nhận đường dẫn nội bộ).</summary>
    public string? ReturnUrl { get; set; }

    /// <summary>Thông báo lỗi hiện trên form (sai mật khẩu, bị khóa tạm...).</summary>
    public string? Loi { get; set; }
}
