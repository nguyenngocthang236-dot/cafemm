namespace QuanCafe.Helpers;

/// <summary>
/// Lưu / xóa ảnh do quản lý tải lên (ảnh combo, ảnh quảng cáo) trong wwwroot.
/// Loại ảnh được nhận biết theo NỘI DUNG file (JPG / PNG / WEBP), không tin tên file hay Content-Type trình duyệt gửi.
/// </summary>
public static class AnhUpload
{
    public const long DungLuongToiDa = 5 * 1024 * 1024;   // 5MB

    private static string WebRoot(IWebHostEnvironment env) =>
        string.IsNullOrEmpty(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;

    /// <summary>
    /// Kiểm tra rồi lưu ảnh vào wwwroot/&lt;thuMuc&gt;/&lt;tienTo&gt;-&lt;mã ngẫu nhiên&gt;.&lt;đuôi&gt;.
    /// Trả về (đường dẫn tương đối kiểu "images/combo/abc.jpg", null) nếu thành công, hoặc (null, thông báo lỗi).
    /// </summary>
    public static async Task<(string? DuongDan, string? Loi)> LuuAsync(
        IFormFile file, IWebHostEnvironment env, string thuMuc, string tienTo)
    {
        if (file.Length == 0) return (null, "File ảnh rỗng.");
        if (file.Length > DungLuongToiDa) return (null, "Ảnh quá lớn, chỉ nhận ảnh JPG, PNG, WEBP dưới 5MB.");

        var duoi = await QrThanhToan.DocDuoiTuNoiDungAsync(file);
        if (duoi == null) return (null, "File không phải ảnh hợp lệ (chỉ nhận JPG, PNG, WEBP).");

        var thuMucVatLy = Path.Combine(WebRoot(env), thuMuc.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(thuMucVatLy);

        var tenFile = tienTo + "-" + Guid.NewGuid().ToString("N")[..12] + duoi;
        await using (var stream = new FileStream(Path.Combine(thuMucVatLy, tenFile), FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }
        return (thuMuc + "/" + tenFile, null);
    }

    /// <summary>
    /// Xóa file ảnh, CHỈ khi nằm đúng trong thư mục cho phép (chặn đường dẫn kiểu "../").
    /// Không ném lỗi: ảnh mồ côi chỉ tốn chỗ, không được làm hỏng thao tác chính.
    /// </summary>
    public static void XoaNeuHopLe(IWebHostEnvironment env, string? duongDanTuongDoi, string thuMucChoPhep)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(duongDanTuongDoi)) return;

            var s = duongDanTuongDoi.Trim().Replace('\\', '/').TrimStart('/');
            if (s.Contains("..", StringComparison.Ordinal)) return;
            if (!s.StartsWith(thuMucChoPhep + "/", StringComparison.OrdinalIgnoreCase)) return;

            var duongDan = Path.GetFullPath(Path.Combine(WebRoot(env), s.Replace('/', Path.DirectorySeparatorChar)));
            var goc = Path.GetFullPath(Path.Combine(WebRoot(env), thuMucChoPhep.Replace('/', Path.DirectorySeparatorChar)))
                      + Path.DirectorySeparatorChar;
            if (!duongDan.StartsWith(goc, StringComparison.OrdinalIgnoreCase)) return;

            if (File.Exists(duongDan)) File.Delete(duongDan);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // bỏ qua
        }
    }
}
