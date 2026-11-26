using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.Helpers;
using QuanCafe.Models;

namespace QuanCafe.Controllers;

/// <summary>
/// Quản lý Combo (mục "Combo" ở "Các tác vụ khác"): gộp nhiều món với giá do quản lý tự đặt.
///   GET    /api/combo        -> toàn bộ combo (kể cả đang tắt)
///   POST   /api/combo        -> tạo (multipart: ten, moTa, gia, hoatDong, itemsJson, anh)
///   PUT    /api/combo/{id}   -> sửa (thêm xoaAnh=true để bỏ ảnh)
///   DELETE /api/combo/{id}   -> xóa
/// itemsJson là chuỗi JSON dạng [{"idSanPham":1,"soLuong":2}, ...].
/// </summary>
[Authorize(Roles = VaiTro.Admin)]
public class ComboController : Controller
{
    private const string ThuMucAnh = "images/combo";
    private const int TenToiDa = 100;
    private const int MoTaToiDa = 300;
    private const int SoMonToiDa = 20;
    private const int SoLuongMoiMonToiDa = 50;
    private const decimal GiaToiDa = 999_999_999_999m;   // decimal(12,0)

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ComboController> _logger;

    public ComboController(AppDbContext db, IWebHostEnvironment env, ILogger<ComboController> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    private sealed class ThanhPhanJson
    {
        public int IdSanPham { get; set; }
        public int SoLuong { get; set; }
    }

    private static object ToDto(Combo c) => new
    {
        id = c.Idcombo,
        ten = c.Tencombo,
        moTa = c.Mota,
        gia = c.Gia,
        hoatDong = c.Hoatdong,
        anh = AnhMon.Url(c.Hinhanh),
        giaGoc = c.ComboChitiets.Sum(x => x.IdsanphamNavigation.Gia * x.Soluong),
        mons = c.ComboChitiets
            .OrderBy(x => x.IdsanphamNavigation.Tensanpham)
            .Select(x => new { idSanPham = x.Idsanpham, ten = x.IdsanphamNavigation.Tensanpham, soLuong = x.Soluong, giaLe = x.IdsanphamNavigation.Gia })
            .ToList()
    };

    [HttpGet("api/combo")]
    public async Task<IActionResult> DanhSach()
    {
        var ds = await _db.Combos.AsNoTracking()
            .Include(c => c.ComboChitiets).ThenInclude(ct => ct.IdsanphamNavigation)
            .OrderByDescending(c => c.Hoatdong).ThenBy(c => c.Tencombo)
            .ToListAsync();
        return Ok(ds.Select(ToDto).ToList());
    }

    /// <summary>Kiểm tra dữ liệu gửi lên. Trả về thông báo lỗi, hoặc null nếu hợp lệ (khi đó <paramref name="monTrongCombo"/> đã gộp theo món).</summary>
    private async Task<string?> KiemTraAsync(string? ten, string? moTa, decimal? gia, string? itemsJson,
        List<KeyValuePair<int, int>> monTrongCombo)
    {
        if (string.IsNullOrWhiteSpace(ten)) return "Tên combo không được để trống.";
        if (ten.Trim().Length > TenToiDa) return $"Tên combo tối đa {TenToiDa} ký tự.";
        if (moTa != null && moTa.Trim().Length > MoTaToiDa) return $"Mô tả tối đa {MoTaToiDa} ký tự.";
        if (gia == null) return "Bạn chưa nhập giá combo.";
        if (gia.Value <= 0 || gia.Value > GiaToiDa || gia.Value != Math.Floor(gia.Value))
            return "Giá combo phải là số nguyên đồng lớn hơn 0.";

        List<ThanhPhanJson>? ds;
        try
        {
            ds = string.IsNullOrWhiteSpace(itemsJson)
                ? null
                : JsonSerializer.Deserialize<List<ThanhPhanJson>>(itemsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return "Danh sách món trong combo không hợp lệ.";
        }
        if (ds == null || ds.Count == 0) return "Combo cần có ít nhất một món.";

        // Gộp các dòng trùng món
        var gop = new Dictionary<int, int>();
        foreach (var t in ds)
        {
            if (t.SoLuong < 1 || t.SoLuong > SoLuongMoiMonToiDa)
                return $"Số lượng mỗi món trong combo phải từ 1 đến {SoLuongMoiMonToiDa}.";
            gop[t.IdSanPham] = (gop.TryGetValue(t.IdSanPham, out var daCo) ? daCo : 0) + t.SoLuong;
        }
        if (gop.Count > SoMonToiDa) return $"Combo tối đa {SoMonToiDa} món khác nhau.";
        if (gop.Values.Any(v => v > SoLuongMoiMonToiDa)) return $"Số lượng mỗi món trong combo tối đa {SoLuongMoiMonToiDa}.";

        var ids = gop.Keys.ToList();
        var tonTai = await _db.Sanphams.AsNoTracking().CountAsync(s => ids.Contains(s.Idsanpham));
        if (tonTai != ids.Count) return "Có món trong combo không còn tồn tại. Hãy tải lại danh sách món.";

        monTrongCombo.AddRange(gop);
        return null;
    }

    [HttpPost("api/combo")]
    public async Task<IActionResult> Them([FromForm] string? ten, [FromForm] string? moTa, [FromForm] decimal? gia,
        [FromForm] bool? hoatDong, [FromForm] string? itemsJson, [FromForm] IFormFile? anh)
    {
        var mons = new List<KeyValuePair<int, int>>();
        var loi = await KiemTraAsync(ten, moTa, gia, itemsJson, mons);
        if (loi != null) return BadRequest(new { loi });

        string? duongDanAnh = null;
        if (anh != null && anh.Length > 0)
        {
            try
            {
                var (dd, loiAnh) = await AnhUpload.LuuAsync(anh, _env, ThuMucAnh, "combo");
                if (dd == null) return BadRequest(new { loi = loiAnh });
                duongDanAnh = dd;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Không ghi được ảnh combo {Ten}", ten);
                return StatusCode(500, new { loi = "Không lưu được ảnh trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/combo." });
            }
        }

        var combo = new Combo
        {
            Tencombo = ten!.Trim(),
            Mota = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
            Gia = gia!.Value,
            Hinhanh = duongDanAnh,
            Hoatdong = hoatDong ?? true,
            Thoigiantao = DateTime.Now
        };
        foreach (var m in mons) combo.ComboChitiets.Add(new ComboChitiet { Idsanpham = m.Key, Soluong = m.Value });

        try
        {
            _db.Combos.Add(combo);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            AnhUpload.XoaNeuHopLe(_env, duongDanAnh, ThuMucAnh);
            _logger.LogError(ex, "Lỗi SQL khi tạo combo {Ten}", ten);
            return StatusCode(500, new { loi = "Không lưu được combo vào SQL Server. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }

        return Ok(new { ok = true, id = combo.Idcombo });
    }

    [HttpPut("api/combo/{id:int}")]
    public async Task<IActionResult> Sua(int id, [FromForm] string? ten, [FromForm] string? moTa, [FromForm] decimal? gia,
        [FromForm] bool? hoatDong, [FromForm] string? itemsJson, [FromForm] IFormFile? anh, [FromForm] bool? xoaAnh)
    {
        var combo = await _db.Combos.Include(c => c.ComboChitiets).FirstOrDefaultAsync(c => c.Idcombo == id);
        if (combo == null) return NotFound(new { loi = "Không tìm thấy combo." });

        var mons = new List<KeyValuePair<int, int>>();
        var loi = await KiemTraAsync(ten, moTa, gia, itemsJson, mons);
        if (loi != null) return BadRequest(new { loi });

        var anhCu = combo.Hinhanh;
        string? anhMoi = null;
        if (anh != null && anh.Length > 0)
        {
            try
            {
                var (dd, loiAnh) = await AnhUpload.LuuAsync(anh, _env, ThuMucAnh, "combo");
                if (dd == null) return BadRequest(new { loi = loiAnh });
                anhMoi = dd;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Không ghi được ảnh combo {Id}", id);
                return StatusCode(500, new { loi = "Không lưu được ảnh trên máy chủ. Kiểm tra quyền ghi thư mục wwwroot/images/combo." });
            }
        }

        combo.Tencombo = ten!.Trim();
        combo.Mota = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        combo.Gia = gia!.Value;
        combo.Hoatdong = hoatDong ?? combo.Hoatdong;
        if (anhMoi != null) combo.Hinhanh = anhMoi;
        else if (xoaAnh == true) combo.Hinhanh = null;

        // Cập nhật danh sách món tại chỗ (sửa số lượng / xóa món thừa / thêm món mới), tránh đụng khóa duy nhất (combo, món).
        var moi = mons.ToDictionary(k => k.Key, k => k.Value);
        foreach (var cu in combo.ComboChitiets.ToList())
        {
            if (moi.TryGetValue(cu.Idsanpham, out var soLuongMoi))
            {
                cu.Soluong = soLuongMoi;
                moi.Remove(cu.Idsanpham);
            }
            else
            {
                _db.ComboChitiets.Remove(cu);
            }
        }
        foreach (var kv in moi) combo.ComboChitiets.Add(new ComboChitiet { Idsanpham = kv.Key, Soluong = kv.Value });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            AnhUpload.XoaNeuHopLe(_env, anhMoi, ThuMucAnh);
            _logger.LogError(ex, "Lỗi SQL khi sửa combo {Id}", id);
            return StatusCode(500, new { loi = "Không lưu được combo vào SQL Server. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }

        // Lưu xong mới dọn ảnh cũ
        if (anhMoi != null || xoaAnh == true) AnhUpload.XoaNeuHopLe(_env, anhCu, ThuMucAnh);

        return Ok(new { ok = true, id = combo.Idcombo });
    }

    [HttpDelete("api/combo/{id:int}")]
    public async Task<IActionResult> Xoa(int id)
    {
        var combo = await _db.Combos.FirstOrDefaultAsync(c => c.Idcombo == id);
        if (combo == null) return NotFound(new { loi = "Không tìm thấy combo." });

        var anh = combo.Hinhanh;
        try
        {
            _db.Combos.Remove(combo);   // chi tiết combo tự xóa theo (ON DELETE CASCADE); đơn cũ đã tách thành từng món nên không bị ảnh hưởng
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Lỗi SQL khi xóa combo {Id}", id);
            return StatusCode(500, new { loi = "Không xóa được combo. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }

        AnhUpload.XoaNeuHopLe(_env, anh, ThuMucAnh);
        return Ok(new { ok = true });
    }
}
