using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanCafe.Helpers;

namespace QuanCafe.Controllers;

/// <summary>
/// Quảng cáo trên trang thực đơn của khách (mục "Quảng cáo" ở "Các tác vụ khác" trên Dashboard).
///   GET    /api/quang-cao   -> { coAnh, url, link }
///   POST   /api/quang-cao   -> multipart: "anh" (ảnh mới, tuỳ chọn nếu đã có ảnh) + "link" (đường dẫn khi bấm vào)
///   DELETE /api/quang-cao   -> gỡ quảng cáo (giao diện khách trở về như cũ)
/// </summary>
[Authorize(Roles = VaiTro.Admin)]
public class QuangCaoController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<QuangCaoController> _logger;

    public QuangCaoController(IWebHostEnvironment env, ILogger<QuangCaoController> logger)
    {
        _env = env;
        _logger = logger;
    }

    [HttpGet("api/quang-cao")]
    public IActionResult Xem()
    {
        var qc = QuangCao.Doc(_env);
        return Ok(new { coAnh = qc != null, url = qc?.Url, link = qc?.Link });
    }

    [HttpPost("api/quang-cao")]
    public async Task<IActionResult> Luu([FromForm] IFormFile? anh, [FromForm] string? link)
    {
        if (!QuangCao.ChuanHoaLink(link, out var linkChuan, out var loiLink))
            return BadRequest(new { loi = loiLink });

        var tenCu = QuangCao.TenFileAnh(_env);
        var coAnhCu = QuangCao.Doc(_env) != null;
        var coAnhMoi = anh != null && anh.Length > 0;
        if (!coAnhMoi && !coAnhCu)
            return BadRequest(new { loi = "Bạn chưa chọn ảnh quảng cáo." });

        try
        {
            if (coAnhMoi)
            {
                var (duongDan, loi) = await AnhUpload.LuuAsync(anh!, _env, QuangCao.ThuMucTuongDoi, "quang-cao");
                if (duongDan == null) return BadRequest(new { loi });

                var tenMoi = Path.GetFileName(duongDan);
                QuangCao.Ghi(_env, tenMoi, linkChuan);

                // Đã ghi xong thông tin mới mới xóa ảnh cũ: lỗi giữa chừng thì quảng cáo cũ vẫn còn nguyên.
                if (!string.IsNullOrEmpty(tenCu) && tenCu != tenMoi)
                    AnhUpload.XoaNeuHopLe(_env, QuangCao.ThuMucTuongDoi + "/" + tenCu, QuangCao.ThuMucTuongDoi);
            }
            else
            {
                QuangCao.Ghi(_env, tenCu!, linkChuan);   // chỉ đổi đường dẫn, giữ ảnh
            }

            var qc = QuangCao.Doc(_env);
            return Ok(new { ok = true, coAnh = qc != null, url = qc?.Url, link = qc?.Link });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Không lưu được quảng cáo");
            return StatusCode(500, new { loi = "Không lưu được quảng cáo trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/qc." });
        }
    }

    [HttpDelete("api/quang-cao")]
    public IActionResult Xoa()
    {
        try
        {
            var ten = QuangCao.TenFileAnh(_env);
            QuangCao.XoaJson(_env);
            if (!string.IsNullOrEmpty(ten))
                AnhUpload.XoaNeuHopLe(_env, QuangCao.ThuMucTuongDoi + "/" + ten, QuangCao.ThuMucTuongDoi);
            return Ok(new { ok = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Không xóa được quảng cáo");
            return StatusCode(500, new { loi = "Không xóa được quảng cáo trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/qc." });
        }
    }
}
