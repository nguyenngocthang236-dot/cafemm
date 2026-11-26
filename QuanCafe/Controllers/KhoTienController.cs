using Microsoft.AspNetCore.Authorization;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using QuanCafe.Helpers;
using Microsoft.EntityFrameworkCore;
using QuanCafe.Models;

namespace QuanCafe.Controllers;

/// <summary>
/// "Kho": sổ ghi số tiền hiện có ở quán mỗi lần nhân viên cắt ca (thay cho sổ sách).
///   GET    /api/kho-tien?ngay=yyyy-MM-dd   -> các lần ghi (mới nhất trước), có thể lọc theo ngày
///   POST   /api/kho-tien                   -> { soTien, ghiChu } (giờ và ngày do máy chủ ghi)
///   DELETE /api/kho-tien/{id}              -> xóa một dòng ghi nhầm
/// </summary>
[Authorize(Roles = VaiTro.AdminHoacNhanVien)]
public class KhoTienController : Controller
{
    private const decimal SoTienToiDa = 999_999_999_999m;
    private const int GhiChuToiDa = 255;

    private readonly AppDbContext _db;
    private readonly ILogger<KhoTienController> _logger;

    public KhoTienController(AppDbContext db, ILogger<KhoTienController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public sealed record KhoTienRequest(decimal? SoTien, string? GhiChu);

    [HttpGet("api/kho-tien")]
    public async Task<IActionResult> DanhSach([FromQuery] string? ngay)
    {
        var truyVan = _db.KhoTiens.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ngay))
        {
            if (!DateTime.TryParseExact(ngay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tu))
                return BadRequest(new { loi = "Ngày không hợp lệ." });
            var den = tu.AddDays(1);
            truyVan = truyVan.Where(k => k.Thoigian >= tu && k.Thoigian < den);
        }

        var dong = await truyVan
            .OrderByDescending(k => k.Thoigian).ThenByDescending(k => k.Idkho)
            .Take(500)
            .ToListAsync();

        return Ok(dong.Select(k => new
        {
            id = k.Idkho,
            soTien = k.Sotien,
            gio = k.Thoigian.ToString("HH:mm", CultureInfo.InvariantCulture),
            ngay = k.Thoigian.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            ghiChu = k.Ghichu
        }).ToList());
    }

    [HttpPost("api/kho-tien")]
    public async Task<IActionResult> Them([FromBody] KhoTienRequest? yeuCau)
    {
        if (yeuCau?.SoTien == null)
            return BadRequest(new { loi = "Bạn chưa nhập số tiền." });

        var soTien = yeuCau.SoTien.Value;
        if (soTien < 0 || soTien > SoTienToiDa || soTien != Math.Floor(soTien))
            return BadRequest(new { loi = "Số tiền phải là số nguyên từ 0 đến 999.999.999.999." });

        var ghiChu = string.IsNullOrWhiteSpace(yeuCau.GhiChu) ? null : yeuCau.GhiChu.Trim();
        if (ghiChu != null && ghiChu.Length > GhiChuToiDa)
            return BadRequest(new { loi = $"Ghi chú tối đa {GhiChuToiDa} ký tự." });

        var dong = new KhoTien { Sotien = soTien, Thoigian = DateTime.Now, Ghichu = ghiChu };
        try
        {
            _db.KhoTiens.Add(dong);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Lỗi SQL khi ghi số tiền kho");
            return StatusCode(500, new { loi = "Không lưu được vào SQL Server. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }

        return Ok(new { ok = true, id = dong.Idkho });
    }

    [HttpDelete("api/kho-tien/{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        try
        {
            var soDong = await _db.KhoTiens.Where(k => k.Idkho == id).ExecuteDeleteAsync();
            if (soDong == 0) return NotFound(new { loi = "Không tìm thấy dòng này (có thể đã bị xóa)." });
            return Ok(new { ok = true });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Lỗi SQL khi xóa dòng kho {Id}", id);
            return StatusCode(500, new { loi = "Không xóa được. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }
    }
}
