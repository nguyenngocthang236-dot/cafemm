using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanCafe.Helpers;

namespace QuanCafe.Controllers;

/// <summary>
/// Ảnh mã QR tài khoản ngân hàng của quán (mục "Ảnh mã QR" ở "Các tác vụ khác" trên Dashboard).
/// Giống các API khác của khu quản lý (api/donhang, api/sale...): hiện chưa có đăng nhập.
///   GET    /api/qr-thanh-toan   -> { coAnh, url }
///   POST   /api/qr-thanh-toan   -> tải ảnh mới lên (multipart/form-data, trường "anh"), thay ảnh cũ
///   DELETE /api/qr-thanh-toan   -> xóa ảnh
/// </summary>
public class QrThanhToanController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<QrThanhToanController> _logger;

    public QrThanhToanController(IWebHostEnvironment env, ILogger<QrThanhToanController> logger)
    {
        _env = env;
        _logger = logger;
    }

    [Authorize(Roles = VaiTro.AdminHoacNhanVien)]
    [HttpGet("api/qr-thanh-toan")]
    public IActionResult Xem()
    {
        var url = QrThanhToan.Url(_env);
        return Ok(new { coAnh = url != null, url });
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost("api/qr-thanh-toan")]
    public async Task<IActionResult> Luu([FromForm] IFormFile? anh)
    {
        if (anh == null || anh.Length == 0)
            return BadRequest(new { loi = "Bạn chưa chọn ảnh mã QR." });
        if (anh.Length > QrThanhToan.DungLuongToiDa)
            return BadRequest(new { loi = "Ảnh quá lớn, chỉ nhận ảnh JPG, PNG, WEBP dưới 5MB." });

        var duoi = await QrThanhToan.DocDuoiTuNoiDungAsync(anh);
        if (duoi == null)
            return BadRequest(new { loi = "File không phải ảnh hợp lệ (chỉ nhận JPG, PNG, WEBP)." });

        var thuMuc = QrThanhToan.ThuMucVatLy(_env);
        var dich = Path.Combine(thuMuc, QrThanhToan.TenFile + duoi);
        var tam = Path.Combine(thuMuc, Guid.NewGuid().ToString("N") + ".tmp");

        try
        {
            Directory.CreateDirectory(thuMuc);

            // Ghi ra file tạm trước: nếu ghi dở dang thì ảnh QR đang dùng không bị hỏng.
            await using (var stream = new FileStream(tam, FileMode.CreateNew))
            {
                await anh.CopyToAsync(stream);
            }

            System.IO.File.Move(tam, dich, true);          // đè lên ảnh cũ cùng đuôi
            QrThanhToan.XoaCacFileQr(_env, dich);          // xóa ảnh cũ khác đuôi (png <-> jpg <-> webp)

            return Ok(new { ok = true, url = QrThanhToan.Url(_env) });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Không ghi được ảnh mã QR thanh toán");
            try { if (System.IO.File.Exists(tam)) System.IO.File.Delete(tam); } catch { /* bỏ qua: chỉ là file tạm */ }
            return StatusCode(500, new { loi = "Không lưu được ảnh trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/qr." });
        }
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpDelete("api/qr-thanh-toan")]
    public IActionResult Xoa()
    {
        try
        {
            QrThanhToan.XoaCacFileQr(_env);
            return Ok(new { ok = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Không xóa được ảnh mã QR thanh toán");
            return StatusCode(500, new { loi = "Không xóa được ảnh trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/qr." });
        }
    }
}
