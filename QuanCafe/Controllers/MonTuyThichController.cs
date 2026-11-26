using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.CustomDrink.Dtos;
using QuanCafe.CustomDrink.Entities;
using QuanCafe.CustomDrink.Exceptions;
using QuanCafe.CustomDrink.Infrastructure;
using QuanCafe.CustomDrink.Services;
using QuanCafe.Helpers;
using QuanCafe.Models;

namespace QuanCafe.Controllers;

/// <summary>
/// "Món tùy thích" phía khách: các công thức do khách tạo và đã được quán duyệt, kèm đánh giá sao 1-5.
///   GET  /api/mon-tuy-thich                    -> danh sách món đã duyệt (sao trung bình làm tròn 1 chữ số thập phân)
///   POST /api/mon-tuy-thich/{id}/danh-gia      -> { soSao } khách chấm / đổi sao (mỗi khách một đánh giá cho mỗi món)
///   POST /api/mon-tuy-thich/{id}/them-vao-gio  -> { soLuong } đưa món vào giỏ hàng
/// Khách khác không thấy món chưa được duyệt; chủ món không tự chấm sao cho món của mình.
/// </summary>
public class MonTuyThichController : Controller
{
    private readonly AppDbContext _db;
    private readonly ICurrentCustomerAccessor _khach;
    private readonly ICustomOrderService _gioTuyChinh;

    public MonTuyThichController(AppDbContext db, ICurrentCustomerAccessor khach, ICustomOrderService gioTuyChinh)
    {
        _db = db;
        _khach = khach;
        _gioTuyChinh = gioTuyChinh;
    }

    public sealed record DanhGiaRequest(int SoSao);
    public sealed record ThemGioRequest(int SoLuong = 1);

    public sealed record MonTuyThichDto(
        int Id, string Ten, string? GhiChu, int IdMonNen, string MonNen, IReadOnlyList<RecipeOptionDto> TuyChon,
        decimal Gia, bool DatDuoc, double? SoSao, int SoDanhGia, int? SaoCuaToi, bool CuaToi);

    private IQueryable<UserSavedRecipe> DaDuyetKemChiTiet() =>
        _db.UserSavedRecipes
            .Include(s => s.CustomRecipe).ThenInclude(r => r.Sanpham)
            .Include(s => s.CustomRecipe).ThenInclude(r => r.Details).ThenInclude(d => d.Option).ThenInclude(o => o.OptionGroup)
            .AsSplitQuery()
            .Where(s => s.ApprovalStatus == MonTuyThich.DaDuyet);

    [HttpGet("api/mon-tuy-thich")]
    public async Task<IActionResult> DanhSach(CancellationToken ct)
    {
        var toi = _khach.TryGetCustomerId();

        var rows = await DaDuyetKemChiTiet().AsNoTracking()
            .OrderByDescending(s => s.ReviewedAt).ThenByDescending(s => s.Id)
            .Take(100)
            .ToListAsync(ct);

        var ids = rows.Select(r => r.Id).ToList();
        var sao = await _db.RecipeRatings.AsNoTracking()
            .Where(r => ids.Contains(r.UserSavedRecipeId))
            .GroupBy(r => r.UserSavedRecipeId)
            .Select(g => new { Id = g.Key, Tb = g.Average(x => (double)x.Stars), Dem = g.Count() })
            .ToDictionaryAsync(x => x.Id, ct);

        var saoCuaToi = new Dictionary<int, int>();
        if (toi.HasValue)
        {
            var khachId = toi.Value;
            saoCuaToi = await _db.RecipeRatings.AsNoTracking()
                .Where(r => r.CustomerId == khachId && ids.Contains(r.UserSavedRecipeId))
                .ToDictionaryAsync(r => r.UserSavedRecipeId, r => (int)r.Stars, ct);
        }

        var ketQua = new List<MonTuyThichDto>();
        foreach (var s in rows)
        {
            var coSao = sao.TryGetValue(s.Id, out var tk);
            ketQua.Add(new MonTuyThichDto(
                s.Id, s.Name, s.Note, s.CustomRecipe.Idsanpham, s.CustomRecipe.Sanpham.Tensanpham,
                RecipeMapper.ToOptions(s.CustomRecipe), RecipeMapper.CurrentPrice(s.CustomRecipe),
                RecipeMapper.IsAvailable(s.CustomRecipe),
                coSao ? MonTuyThich.LamTronSao(tk!.Tb) : null,
                coSao ? tk!.Dem : 0,
                saoCuaToi.TryGetValue(s.Id, out var cua) ? cua : null,
                toi.HasValue && s.CustomerId == toi.Value));
        }

        // Món được chấm cao xếp trước; chưa ai chấm thì xếp sau, giữ thứ tự mới duyệt trước.
        return Ok(ketQua.OrderByDescending(m => m.SoSao ?? 0).ThenByDescending(m => m.SoDanhGia).ToList());
    }

    [HttpPost("api/mon-tuy-thich/{id:int}/danh-gia")]
    public async Task<IActionResult> DanhGia(int id, [FromBody] DanhGiaRequest? yeuCau, CancellationToken ct)
    {
        if (yeuCau == null || yeuCau.SoSao < 1 || yeuCau.SoSao > 5)
            return BadRequest(new { loi = "Số sao phải từ 1 đến 5." });

        var mon = await _db.UserSavedRecipes.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.ApprovalStatus == MonTuyThich.DaDuyet, ct);
        if (mon == null)
            return NotFound(new { loi = "Món này không còn trong danh sách Món tùy thích." });

        var khachId = await _khach.GetOrCreateCustomerIdAsync(ct);
        if (mon.CustomerId == khachId)
            return BadRequest(new { loi = "Bạn không thể tự chấm sao cho món của mình." });

        var sao = (byte)yeuCau.SoSao;
        try
        {
            await LuuSaoAsync(id, khachId, sao, ct);
        }
        catch (DbUpdateException)
        {
            // Hai lượt chấm của cùng một khách đến cùng lúc (vi phạm khóa duy nhất): thử lại một lần theo hướng "cập nhật".
            _db.ChangeTracker.Clear();
            await LuuSaoAsync(id, khachId, sao, ct);
        }

        var tk = await _db.RecipeRatings.AsNoTracking()
            .Where(r => r.UserSavedRecipeId == id)
            .GroupBy(r => r.UserSavedRecipeId)
            .Select(g => new { Tb = g.Average(x => (double)x.Stars), Dem = g.Count() })
            .FirstOrDefaultAsync(ct);

        return Ok(new
        {
            ok = true,
            soSao = tk == null ? (double?)null : MonTuyThich.LamTronSao(tk.Tb),
            soDanhGia = tk?.Dem ?? 0,
            saoCuaToi = (int)sao
        });
    }

    private async Task LuuSaoAsync(int idMon, Guid khachId, byte sao, CancellationToken ct)
    {
        var cu = await _db.RecipeRatings.FirstOrDefaultAsync(r => r.UserSavedRecipeId == idMon && r.CustomerId == khachId, ct);
        if (cu == null)
        {
            _db.RecipeRatings.Add(new RecipeRating
            {
                UserSavedRecipeId = idMon,
                CustomerId = khachId,
                Stars = sao,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }
        else
        {
            cu.Stars = sao;
            cu.UpdatedAt = DateTime.Now;
        }
        await _db.SaveChangesAsync(ct);
    }

    [HttpPost("api/mon-tuy-thich/{id:int}/them-vao-gio")]
    public async Task<IActionResult> ThemVaoGio(int id, [FromBody] ThemGioRequest? yeuCau, CancellationToken ct)
    {
        var soLuong = yeuCau?.SoLuong ?? 1;
        if (soLuong < 1 || soLuong > 20)
            return BadRequest(new { loi = "Số lượng phải từ 1 đến 20." });

        var mon = await DaDuyetKemChiTiet().AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (mon == null)
            return NotFound(new { loi = "Món này không còn trong danh sách Món tùy thích." });

        try
        {
            // Báo giá lại từ database (món nền còn hàng không, lựa chọn còn bán không) rồi mới bỏ vào giỏ.
            var gio = await _gioTuyChinh.AddToCartAsync(
                new AddToCartRequest(mon.CustomRecipe.Idsanpham, RecipeMapper.ToSelections(mon.CustomRecipe), soLuong), ct);
            return Ok(new { ok = true, soLuongTuyChinh = gio.TotalQuantity });
        }
        catch (CustomDrinkException ex)
        {
            return BadRequest(new { loi = ex.Message });
        }
    }
}
