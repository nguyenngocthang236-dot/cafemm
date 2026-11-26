namespace QuanCafe.Helpers;

/// <summary>
/// Ảnh mã QR tài khoản ngân hàng của quán (quản lý tải lên ở "Các tác vụ khác" -> "Ảnh mã QR").
/// Lưu thành MỘT file duy nhất trong wwwroot/images/qr/qr-thanh-toan.(png|jpg|webp), không cần thêm bảng database.
/// Tải ảnh mới thì thay thế ảnh cũ.
/// </summary>
public static class QrThanhToan
{
    public const string TenFile = "qr-thanh-toan";
    public const long DungLuongToiDa = 5 * 1024 * 1024;   // 5MB

    private static readonly string[] CacDuoi = { ".png", ".jpg", ".webp" };

    /// <summary>Thư mục vật lý: &lt;wwwroot&gt;/images/qr (không phụ thuộc thư mục chạy lệnh).</summary>
    public static string ThuMucVatLy(IWebHostEnvironment env)
    {
        var webRoot = env.WebRootPath;
        if (string.IsNullOrEmpty(webRoot)) webRoot = Path.Combine(env.ContentRootPath, "wwwroot");
        return Path.Combine(webRoot, "images", "qr");
    }

    /// <summary>Đường dẫn file QR đang dùng (file mới nhất nếu lỡ có nhiều file), hoặc null nếu chưa có.</summary>
    public static string? TimFile(IWebHostEnvironment env)
    {
        var thuMuc = ThuMucVatLy(env);
        if (!Directory.Exists(thuMuc)) return null;

        return CacDuoi
            .Select(d => Path.Combine(thuMuc, TenFile + d))
            .Where(p => File.Exists(p))
            .OrderByDescending(p => File.GetLastWriteTimeUtc(p))
            .FirstOrDefault();
    }

    /// <summary>Địa chỉ ảnh để trình duyệt tải, ví dụ "/images/qr/qr-thanh-toan.png?v=638...". Chưa có ảnh -> null.</summary>
    public static string? Url(IWebHostEnvironment env)
    {
        var file = TimFile(env);
        if (file == null) return null;
        // ?v=... đổi theo giờ ghi file, để trình duyệt không giữ ảnh QR cũ sau khi quản lý thay ảnh mới.
        return "/images/qr/" + Path.GetFileName(file) + "?v=" + File.GetLastWriteTimeUtc(file).Ticks;
    }

    /// <summary>
    /// Nhận biết loại ảnh theo NỘI DUNG file (không tin tên file hay Content-Type do trình duyệt gửi).
    /// Trả về ".png" | ".jpg" | ".webp", hoặc null nếu không phải ảnh hợp lệ.
    /// </summary>
    public static async Task<string?> DocDuoiTuNoiDungAsync(IFormFile file)
    {
        var dau = new byte[12];
        var doc = 0;
        await using (var stream = file.OpenReadStream())
        {
            while (doc < dau.Length)
            {
                var n = await stream.ReadAsync(dau, doc, dau.Length - doc);
                if (n == 0) break;
                doc += n;
            }
        }

        if (doc >= 8 && dau[0] == 0x89 && dau[1] == 0x50 && dau[2] == 0x4E && dau[3] == 0x47
            && dau[4] == 0x0D && dau[5] == 0x0A && dau[6] == 0x1A && dau[7] == 0x0A)
            return ".png";

        if (doc >= 3 && dau[0] == 0xFF && dau[1] == 0xD8 && dau[2] == 0xFF)
            return ".jpg";

        if (doc >= 12
            && dau[0] == 0x52 && dau[1] == 0x49 && dau[2] == 0x46 && dau[3] == 0x46     // "RIFF"
            && dau[8] == 0x57 && dau[9] == 0x45 && dau[10] == 0x42 && dau[11] == 0x50)  // "WEBP"
            return ".webp";

        return null;
    }

    /// <summary>Xóa mọi file QR (mọi đuôi), trừ file có tên đầy đủ là <paramref name="giuLai"/> nếu có truyền.</summary>
    public static void XoaCacFileQr(IWebHostEnvironment env, string? giuLai = null)
    {
        var thuMuc = ThuMucVatLy(env);
        if (!Directory.Exists(thuMuc)) return;

        foreach (var duoi in CacDuoi)
        {
            var p = Path.Combine(thuMuc, TenFile + duoi);
            if (giuLai != null && string.Equals(Path.GetFullPath(p), Path.GetFullPath(giuLai), StringComparison.OrdinalIgnoreCase))
                continue;
            if (File.Exists(p)) File.Delete(p);
        }
    }
}
