using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.CustomDrink.Entities;
using QuanCafe.CustomDrink.Services;
using QuanCafe.Helpers;
using QuanCafe.Models;

namespace QuanCafe.Controllers;

/// <summary>
/// Quản lý duyệt "Món tùy thích" (công thức khách tự tạo rồi gửi cho quán).
///   GET  /api/duyet-mon/dem                 -> { choDuyet }  (số hiện trên nút "Duyệt món tùy thích")
///   GET  /api/duyet-mon?trangThai=choduyet  -> danh sách chờ duyệt (hoặc trangThai=daduyet: đang được đăng)
///   POST /api/duyet-mon/{id}/duyet          -> đăng cho khách xem và chấm sao
///   POST /api/duyet-mon/{id}/tu-choi        -> { lyDo } không đăng
///   POST /api/duyet-mon/{id}/go             -> gỡ món đã đăng
/// Mọi bước chuyển trạng thái là MỘT câu UPDATE có điều kiện trạng thái hiện tại nên hai máy bấm cùng lúc không bị lệch.
/// </summary>
[Authorize(Roles = VaiTro.Admin)]
public class DuyetMonController : Controller
{
    private const int LyDoToiDa = 200;

    private readonly AppDbContext _db;
    private readonly ILogger<DuyetMonController> _logger;

    public DuyetMonController(AppDbContext db, ILogger<DuyetMonController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public sealed record TuChoiRequest(string? LyDo);

    [HttpGet("api/duyet-mon/dem")]
    public async Task<IActionResult> Dem()
    {
        var n = await _db.UserSavedRecipes.AsNoTracking().CountAsync(s => s.ApprovalStatus == MonTuyThich.ChoDuyet);
        return Ok(new { choDuyet = n });
    }

    [HttpGet("api/duyet-mon")]
    public async Task<IActionResult> DanhSach([FromQuery] string? trangThai)
    {
        var tt = trangThai == MonTuyThich.DaDuyet ? MonTuyThich.DaDuyet : MonTuyThich.ChoDuyet;

        var rows = await _db.UserSavedRecipes.AsNoTracking()
            .Include(s => s.CustomRecipe).ThenInclude(r => r.Sanpham)
            .Include(s => s.CustomRecipe).ThenInclude(r => r.Details).ThenInclude(d => d.Option).ThenInclude(o => o.OptionGroup)
            .AsSplitQuery()
            .Where(s => s.ApprovalStatus == tt)
            .OrderBy(s => s.SubmittedAt ?? s.CreatedAt).ThenBy(s => s.Id)
            .Take(200)
            .ToListAsync();

        var ids = rows.Select(r => r.Id).ToList();
        var sao = await _db.RecipeRatings.AsNoTracking()
            .Where(r => ids.Contains(r.UserSavedRecipeId))
            .GroupBy(r => r.UserSavedRecipeId)
            .Select(g => new { Id = g.Key, Tb = g.Average(x => (double)x.Stars), Dem = g.Count() })
            .ToDictionaryAsync(x => x.Id);

        var kq = new List<object>();
        foreach (var s in rows)
        {
            var coSao = sao.TryGetValue(s.Id, out var tk);
            kq.Add(new
            {
                id = s.Id,
                ten = s.Name,
                ghiChu = s.Note,
                trangThai = s.ApprovalStatus,
                monNen = s.CustomRecipe.Sanpham.Tensanpham,
                tuyChon = RecipeMapper.ToOptions(s.CustomRecipe)
                    .Select(o => o.OptionName + (o.Quantity > 1 ? " x" + o.Quantity : ""))
                    .ToList(),
                gia = RecipeMapper.CurrentPrice(s.CustomRecipe),
                guiLuc = s.SubmittedAt ?? s.CreatedAt,
                soSao = coSao ? MonTuyThich.LamTronSao(tk!.Tb) : (double?)null,
                soDanhGia = coSao ? tk!.Dem : 0
            });
        }
        return Ok(kq);
    }

    [HttpPost("api/duyet-mon/{id:int}/duyet")]
    public Task<IActionResult> Duyet(int id) =>
        DoiTrangThaiAsync(id, MonTuyThich.ChoDuyet, MonTuyThich.DaDuyet, null);

    [HttpPost("api/duyet-mon/{id:int}/tu-choi")]
    public Task<IActionResult> TuChoi(int id, [FromBody] TuChoiRequest? yeuCau)
    {
        var lyDo = string.IsNullOrWhiteSpace(yeuCau?.LyDo) ? "Quán chưa thể duyệt món này." : yeuCau!.LyDo!.Trim();
        if (lyDo.Length > LyDoToiDa) lyDo = lyDo.Substring(0, LyDoToiDa);
        return DoiTrangThaiAsync(id, MonTuyThich.ChoDuyet, MonTuyThich.TuChoi, lyDo);
    }

    [HttpPost("api/duyet-mon/{id:int}/go")]
    public Task<IActionResult> Go(int id) =>
        DoiTrangThaiAsync(id, MonTuyThich.DaDuyet, MonTuyThich.TuChoi, "Quán đã gỡ món này khỏi danh sách Món tùy thích.");

    private async Task<IActionResult> DoiTrangThaiAsync(int id, string tu, string den, string? ghiChu)
    {
        DateTime? bayGio = DateTime.Now;
        try
        {
            var soDong = await _db.UserSavedRecipes
                .Where(s => s.Id == id && s.ApprovalStatus == tu)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.ApprovalStatus, den)
                    .SetProperty(x => x.ReviewedAt, bayGio)
                    .SetProperty(x => x.ReviewNote, ghiChu));

            if (soDong == 0)
            {
                var conTon = await _db.UserSavedRecipes.AsNoTracking().AnyAsync(s => s.Id == id);
                return conTon
                    ? Conflict(new { loi = "Món này vừa được xử lý ở nơi khác. Danh sách sẽ được tải lại." })
                    : NotFound(new { loi = "Không tìm thấy món này (khách có thể đã xóa)." });
            }
            return Ok(new { ok = true, id, trangThai = den });
        }
        catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException)
        {
            _logger.LogError(ex, "Lỗi SQL khi đổi trạng thái duyệt món {Id}", id);
            return StatusCode(500, new { loi = "Không lưu được vào SQL Server. Kiểm tra log ứng dụng để xem lỗi chi tiết." });
        }
    }
}
