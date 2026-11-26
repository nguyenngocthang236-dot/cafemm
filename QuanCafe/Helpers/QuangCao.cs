using System.Text.Json;

namespace QuanCafe.Helpers;

/// <summary>Quảng cáo đang hiển thị: địa chỉ ảnh và (tuỳ chọn) đường dẫn khi khách bấm vào.</summary>
public sealed record QuangCaoInfo(string Url, string? Link);

/// <summary>
/// Một khung quảng cáo trên trang thực đơn của khách (quản lý nhập ở "Các tác vụ khác" -> "Quảng cáo").
/// Lưu bằng 2 file trong wwwroot/images/qc: quang-cao.json (đường dẫn) và ảnh quang-cao-xxxx.(jpg|png|webp).
/// Không có file = không có quảng cáo = giao diện giữ nguyên như cũ.
/// </summary>
public static class QuangCao
{
    public const string ThuMucTuongDoi = "images/qc";
    private const string TenJson = "quang-cao.json";
    private const int LinkToiDa = 500;

    private sealed class DuLieu
    {
        public string? Anh { get; set; }     // chỉ tên file, không có thư mục
        public string? Link { get; set; }
    }

    public static string ThuMucVatLy(IWebHostEnvironment env)
    {
        var webRoot = string.IsNullOrEmpty(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;
        return Path.Combine(webRoot, "images", "qc");
    }

    private static DuLieu? DocDuLieu(IWebHostEnvironment env)
    {
        var json = Path.Combine(ThuMucVatLy(env), TenJson);
        if (!File.Exists(json)) return null;
        return JsonSerializer.Deserialize<DuLieu>(File.ReadAllText(json));
    }

    /// <summary>Quảng cáo hiện tại, hoặc null nếu chưa có / file hỏng (không bao giờ làm lỗi trang thực đơn).</summary>
    public static QuangCaoInfo? Doc(IWebHostEnvironment env)
    {
        try
        {
            var d = DocDuLieu(env);
            if (d == null || string.IsNullOrWhiteSpace(d.Anh)) return null;
            if (d.Anh.IndexOfAny(new[] { '/', '\\' }) >= 0 || d.Anh.Contains("..", StringComparison.Ordinal)) return null;

            var file = Path.Combine(ThuMucVatLy(env), d.Anh);
            if (!File.Exists(file)) return null;

            var link = string.IsNullOrWhiteSpace(d.Link) ? null : d.Link;
            return new QuangCaoInfo("/" + ThuMucTuongDoi + "/" + d.Anh + "?v=" + File.GetLastWriteTimeUtc(file).Ticks, link);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Tên file ảnh quảng cáo đang lưu (để xóa khi thay ảnh), hoặc null.</summary>
    public static string? TenFileAnh(IWebHostEnvironment env)
    {
        try { return DocDuLieu(env)?.Anh; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    public static string? LinkHienTai(IWebHostEnvironment env)
    {
        try { return DocDuLieu(env)?.Link; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>
    /// Chuẩn hóa đường dẫn quảng cáo. Rỗng = không có link (khung chỉ để xem). Thiếu "http(s)://" thì tự thêm "https://".
    /// Chỉ nhận http / https (chặn "javascript:" và các kiểu nguy hiểm khác).
    /// </summary>
    public static bool ChuanHoaLink(string? link, out string? ketQua, out string? loi)
    {
        ketQua = null;
        loi = null;
        link = link?.Trim();
        if (string.IsNullOrEmpty(link)) return true;

        if (link.Length > LinkToiDa)
        {
            loi = $"Đường dẫn quá dài (tối đa {LinkToiDa} ký tự).";
            return false;
        }

        if (!link.Contains("://", StringComparison.Ordinal)) link = "https://" + link;

        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host))
        {
            loi = "Đường dẫn không hợp lệ. Hãy nhập địa chỉ bắt đầu bằng http:// hoặc https://.";
            return false;
        }

        ketQua = uri.AbsoluteUri;
        return true;
    }

    /// <summary>Ghi quang-cao.json (ghi file tạm rồi đổi tên để không bao giờ để lại file ghi dở).</summary>
    public static void Ghi(IWebHostEnvironment env, string tenFileAnh, string? link)
    {
        var thuMuc = ThuMucVatLy(env);
        Directory.CreateDirectory(thuMuc);

        var json = JsonSerializer.Serialize(new DuLieu { Anh = tenFileAnh, Link = link });
        var tam = Path.Combine(thuMuc, Guid.NewGuid().ToString("N") + ".tmp");
        File.WriteAllText(tam, json);
        File.Move(tam, Path.Combine(thuMuc, TenJson), true);
    }

    public static void XoaJson(IWebHostEnvironment env)
    {
        var json = Path.Combine(ThuMucVatLy(env), TenJson);
        if (File.Exists(json)) File.Delete(json);
    }
}
