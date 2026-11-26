using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.CustomDrink.Dtos;
using QuanCafe.CustomDrink.Exceptions;
using QuanCafe.CustomDrink.Infrastructure;
using QuanCafe.CustomDrink.Repositories;
using QuanCafe.CustomDrink.Services;
using QuanCafe.Helpers;
using QuanCafe.Models;
using QuanCafe.ViewModels;

namespace QuanCafe.Controllers;

public class GioHangController : KhachController
{
    // Không còn giới hạn cứng 20 nữa: số lượng khách gọi được CHỈ phụ thuộc vào tồn kho của món
    // (cột sanpham.soluongton). Kho còn bao nhiêu thì gọi được bấy nhiêu.
    // Hằng số này được giữ lại chỉ để MenuController.ChiTiet (đang tham chiếu nó) vẫn chạy đúng;
    // nó bằng mức tồn kho tối đa của một món nên không bao giờ chặn trước kho.
    public new const int SoLuongToiDa = KhoHang.ToiDa;

    /// <summary>Mỗi combo tối đa 20 phần trong giỏ (giống giới hạn của món tự tạo).</summary>
    private const int SoComboToiDa = 20;

    private readonly ICustomOrderService _gioTuyChinh;
    private readonly ICustomDrinkSession _phienTuyChinh;
    private readonly ICurrentCustomerAccessor _khach;

    // Giỏ hàng là MỘT: món thường (Session "GioHang"), món tự tạo (module CustomDrink) và combo (Session "GioHangCombo")
    // cùng hiện ở trang giỏ hàng và được đặt chung trong một đơn.
    public GioHangController(AppDbContext db, ICustomOrderService gioTuyChinh, ICustomDrinkSession phienTuyChinh,
        ICurrentCustomerAccessor khach) : base(db)
    {
        _gioTuyChinh = gioTuyChinh;
        _phienTuyChinh = phienTuyChinh;
        _khach = khach;
    }

    // GET /GioHang
    public async Task<IActionResult> Index()
    {
        var (gio, coThayDoi) = await TaiGioAsync();
        if (coThayDoi && !TempData.ContainsKey("Canh"))
            TempData["Canh"] = "Một số món vừa hết hoặc không còn đủ số lượng nên giỏ hàng đã được điều chỉnh theo kho.";

        await NapTuyChinhVaComboAsync(gio, HttpContext.RequestAborted);

        ViewData["SoLuongGio"] = gio.TongSoLuong;
        return View(gio);
    }

    // GET /GioHang/Dem  -> tổng số phần trong giỏ chung (để trang Công thức tham khảo cập nhật số trên biểu tượng giỏ hàng)
    [HttpGet]
    public IActionResult Dem() => Json(new { tongSoLuong = GioHangDem.Tong(HttpContext.Session) });

    // POST /GioHang/Them   (trang chi tiết món gọi bằng fetch, trả về JSON)
    // conLai = số lượng khách còn có thể thêm cho món này sau lần gọi này (JS dùng để khóa nút +).
    [HttpPost]
    public async Task<IActionResult> Them(int idSanPham, int soLuong)
    {
        if (soLuong < 1)
            return Json(new { ok = false, thongBao = "Số lượng không hợp lệ." });

        var sp = await _db.Sanphams.AsNoTracking().FirstOrDefaultAsync(s => s.Idsanpham == idSanPham);
        if (sp == null)
            return Json(new { ok = false, thongBao = "Không tìm thấy món này.", conLai = 0 });
        if (sp.Soluongton <= 0)
            return Json(new { ok = false, thongBao = "Món này đã hết hàng. Bạn chọn món khác nhé.", conLai = 0 });

        // Được gọi thêm = tồn kho của món trừ đi phần đã có trong giỏ.
        var gio = LayGio();
        var dong = gio.FirstOrDefault(x => x.Idsanpham == idSanPham);
        var daCo = dong?.Soluong ?? 0;
        var conLai = Math.Max(0, sp.Soluongton - daCo);

        if (soLuong > conLai)
        {
            var thongBao = conLai > 0
                ? $"Món này chỉ còn {sp.Soluongton} trong kho, bạn chỉ có thể thêm tối đa {conLai} nữa."
                : $"Món này chỉ còn {sp.Soluongton} trong kho và bạn đã có {daCo} trong giỏ hàng, không thể thêm nữa.";
            return Json(new { ok = false, thongBao, conLai });
        }

        if (dong == null)
            gio.Add(new GioHangItem { Idsanpham = idSanPham, Soluong = soLuong });
        else
            dong.Soluong += soLuong;

        LuuGio(gio);

        // Số hiển thị trên biểu tượng giỏ hàng = tổng số ly. Muốn đếm số loại món thì đổi Sum thành Count.
        return Json(new { ok = true, tongSoLuong = GioHangDem.Tong(HttpContext.Session), conLai = conLai - soLuong });
    }

    // POST /GioHang/ThemCombo   (trang thực đơn gọi bằng fetch, trả về JSON)
    [HttpPost]
    public async Task<IActionResult> ThemCombo(int idCombo, int soLuong)
    {
        if (soLuong < 1)
            return Json(new { ok = false, thongBao = "Số lượng không hợp lệ." });

        var combo = await _db.Combos.AsNoTracking()
            .Include(c => c.ComboChitiets).ThenInclude(x => x.IdsanphamNavigation)
            .FirstOrDefaultAsync(c => c.Idcombo == idCombo && c.Hoatdong);
        if (combo == null || combo.ComboChitiets.Count == 0)
            return Json(new { ok = false, thongBao = "Combo này hiện không còn được bán." });

        var ds = LayCombo();
        var dong = ds.FirstOrDefault(x => x.Idcombo == idCombo);
        var tong = (dong?.Soluong ?? 0) + soLuong;
        if (tong > SoComboToiDa)
            return Json(new { ok = false, thongBao = $"Mỗi combo tối đa {SoComboToiDa} phần trong giỏ hàng." });

        var thieu = combo.ComboChitiets.FirstOrDefault(x => x.IdsanphamNavigation.Soluongton < x.Soluong * tong);
        if (thieu != null)
            return Json(new { ok = false, thongBao = $"Combo này không đủ \"{thieu.IdsanphamNavigation.Tensanpham}\" trong kho để làm {tong} phần." });

        if (dong == null) ds.Add(new GioHangComboItem { Idcombo = idCombo, Soluong = soLuong });
        else dong.Soluong = tong;
        LuuCombo(ds);

        return Json(new { ok = true, tongSoLuong = GioHangDem.Tong(HttpContext.Session) });
    }

    // POST /GioHang/XoaCombo
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XoaCombo(int idCombo)
    {
        var ds = LayCombo();
        ds.RemoveAll(x => x.Idcombo == idCombo);
        LuuCombo(ds);
        return RedirectToAction(nameof(Index));
    }

    // POST /GioHang/XoaTuyChinh
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaTuyChinh(int customRecipeId)
    {
        await _gioTuyChinh.RemoveFromCartAsync(customRecipeId, HttpContext.RequestAborted);
        return RedirectToAction(nameof(Index));
    }

    // POST /GioHang/Xoa
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Xoa(int idSanPham)
    {
        var gio = LayGio();
        gio.RemoveAll(x => x.Idsanpham == idSanPham);
        LuuGio(gio);
        return RedirectToAction(nameof(Index));
    }

    // POST /GioHang/DatHang   -> trừ kho + tạo đơn hàng + chi tiết đơn (cùng một giao dịch)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(string? ghiChu)
    {
        var (gio, coThayDoi) = await TaiGioAsync();

        if (coThayDoi)
        {
            TempData["Canh"] = "Một số món vừa hết hoặc không còn đủ số lượng nên giỏ hàng đã được điều chỉnh. Bạn kiểm tra lại rồi đặt hàng nhé.";
            return RedirectToAction(nameof(Index));
        }
        var tuyChinh = _phienTuyChinh.LoadCart();
        var comboTrongGio = LayCombo();
        if (gio.Dongs.Count == 0 && tuyChinh.Count == 0 && comboTrongGio.Count == 0)
            return RedirectToAction(nameof(Index));

        ghiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        if (ghiChu != null && ghiChu.Length > 200) ghiChu = ghiChu[..200];

        // Giỏ có món tự tạo hoặc combo: đặt chung MỘT đơn (cùng một giao dịch, trừ kho đúng từng món).
        if (tuyChinh.Count > 0 || comboTrongGio.Count > 0)
            return await DatHangChungAsync(gio, comboTrongGio, ghiChu, HttpContext.RequestAborted);

        // Trừ kho và tạo đơn trong CÙNG một giao dịch: lỗi ở bước nào thì cả hai cùng được hoàn lại.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        foreach (var d in gio.Dongs)
        {
            // UPDATE có điều kiện: chỉ trừ được khi kho còn đủ -> không bao giờ bán lố,
            // kể cả khi nhiều khách đặt cùng một món cùng một lúc.
            if (!await KhoHang.ThayDoiAsync(_db, d.Idsanpham, -d.Soluong))
            {
                await transaction.RollbackAsync();
                TempData["Canh"] = $"Món \"{d.Tensanpham}\" vừa có khách khác đặt nên không còn đủ số lượng. Bạn kiểm tra lại giỏ hàng nhé.";
                return RedirectToAction(nameof(Index));
            }
        }

        var donHang = new Donhang
        {
            Idphien = IdPhien,
            Idban = IdBan,
            Trangthai = "choxacnhan",
            Trangthaithanhtoan = "chuathanhtoan",
            Thoigiandat = DateTime.Now,
            Ghichu = ghiChu,
            Tongtien = gio.TongTien      // giá lấy từ database, không tin dữ liệu từ trình duyệt
        };

        foreach (var d in gio.Dongs)
        {
            donHang.Chitietdons.Add(new Chitietdon
            {
                Idsanpham = d.Idsanpham,
                Soluong = d.Soluong,
                Dongia = d.Gia,
                Trangthai = "cholam"
            });
        }

        _db.Donhangs.Add(donHang);

        for (var lan = 1; ; lan++)
        {
            donHang.Madonhang = await TaoMaDonAsync();
            try
            {
                await _db.SaveChangesAsync();
                break;
            }
            catch (DbUpdateException) when (lan < 3)
            {
                // Hai khách đặt cùng một lúc có thể trùng mã đơn -> tạo mã mới rồi lưu lại
            }
        }

        await transaction.CommitAsync();

        HttpContext.Session.Remove(SessionKeys.GioHang);
        return RedirectToAction("ThanhCong", "DonHang", new { maDon = donHang.Madonhang });
    }

    // ---------- Đặt hàng chung (món thường + món tự tạo + combo) ----------

    private async Task<IActionResult> DatHangChungAsync(
        GioHangViewModel gio, List<GioHangComboItem> comboTrongGio, string? ghiChu, CancellationToken ct)
    {
        // Món thường: giá lấy từ database (TaiGioAsync đã đối chiếu tồn kho)
        var dongThuong = new List<ExtraOrderLine>();
        foreach (var d in gio.Dongs)
            dongThuong.Add(new ExtraOrderLine(d.Idsanpham, d.Soluong, d.Gia, null));

        // Combo: tách thành từng món, tổng tiền khớp đúng giá combo
        if (comboTrongGio.Count > 0)
        {
            var ids = comboTrongGio.Select(x => x.Idcombo).Distinct().ToList();
            var combos = await _db.Combos.AsNoTracking()
                .Include(c => c.ComboChitiets).ThenInclude(x => x.IdsanphamNavigation)
                .Where(c => ids.Contains(c.Idcombo) && c.Hoatdong)
                .ToListAsync(ct);

            foreach (var item in comboTrongGio)
            {
                var c = combos.FirstOrDefault(x => x.Idcombo == item.Idcombo);
                if (c == null || c.ComboChitiets.Count == 0)
                {
                    TempData["Canh"] = "Có combo trong giỏ hàng không còn được bán. Bạn kiểm tra lại giỏ hàng nhé.";
                    return RedirectToAction(nameof(Index));
                }

                var thanhPhan = c.ComboChitiets.Select(x => (x.Idsanpham, x.Soluong, x.IdsanphamNavigation.Gia)).ToList();
                foreach (var dong in ComboGia.TachDong(c.Gia, item.Soluong, thanhPhan))
                    dongThuong.Add(new ExtraOrderLine(dong.IdSanPham, dong.SoLuong, dong.DonGia, "Combo: " + c.Tencombo));
            }
        }

        try
        {
            var kq = await _gioTuyChinh.CheckoutAsync(new CheckoutRequest(ghiChu), _khach.TryGetCustomerId(), dongThuong, ct);

            // Giỏ món tự tạo đã được xóa trong CheckoutAsync (sau khi giao dịch hoàn tất); xóa nốt món thường và combo.
            HttpContext.Session.Remove(SessionKeys.GioHang);
            HttpContext.Session.Remove(SessionKeys.GioHangCombo);
            return RedirectToAction("ThanhCong", "DonHang", new { maDon = kq.OrderCode });
        }
        catch (CustomDrinkException ex)
        {
            // Hết hàng giữa chừng, món tự tạo không còn hợp lệ, phiên bàn đã đóng...: giao dịch đã hoàn tác, giỏ còn nguyên.
            TempData["Canh"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>Đọc giỏ món tự tạo + combo từ Session rồi ghép tên, ảnh, giá hiện tại từ database để hiển thị.</summary>
    private async Task NapTuyChinhVaComboAsync(GioHangViewModel vm, CancellationToken ct)
    {
        // --- Món tự tạo ---
        var gioTuyChinh = await _gioTuyChinh.GetCartAsync(ct);
        var idMonNen = gioTuyChinh.Lines.Where(l => l.Quote != null).Select(l => l.Quote!.BaseProductId).Distinct().ToList();
        var anhMonNen = idMonNen.Count == 0
            ? new Dictionary<int, string?>()
            : await _db.Sanphams.AsNoTracking()
                .Where(s => idMonNen.Contains(s.Idsanpham))
                .ToDictionaryAsync(s => s.Idsanpham, s => s.Hinhanh, ct);

        foreach (var l in gioTuyChinh.Lines)
        {
            if (l.Quote == null)
            {
                vm.TuyChinhs.Add(new GioHangDongTuyChinh
                {
                    CustomRecipeId = l.CustomRecipeId,
                    Ten = "Món tự tạo không còn hợp lệ",
                    Soluong = l.Quantity,
                    Loi = l.Problem ?? "Món này không còn đặt được."
                });
                continue;
            }

            anhMonNen.TryGetValue(l.Quote.BaseProductId, out var anh);
            vm.TuyChinhs.Add(new GioHangDongTuyChinh
            {
                CustomRecipeId = l.CustomRecipeId,
                Ten = l.Quote.BaseProductName,
                MoTa = string.IsNullOrWhiteSpace(l.Quote.Description) ? "Không thêm gì" : l.Quote.Description,
                Hinhanh = anh,
                Gia = l.Quote.UnitPrice,
                Soluong = l.Quantity
            });
        }

        // --- Combo ---
        var comboTrongGio = LayCombo();
        if (comboTrongGio.Count == 0) return;

        var ids = comboTrongGio.Select(x => x.Idcombo).Distinct().ToList();
        var combos = await _db.Combos.AsNoTracking()
            .Include(c => c.ComboChitiets).ThenInclude(x => x.IdsanphamNavigation)
            .Where(c => ids.Contains(c.Idcombo) && c.Hoatdong)
            .ToListAsync(ct);

        var conHop = new List<GioHangComboItem>();
        var coThayDoi = false;
        foreach (var item in comboTrongGio)
        {
            var c = combos.FirstOrDefault(x => x.Idcombo == item.Idcombo);
            if (c == null || c.ComboChitiets.Count == 0)
            {
                coThayDoi = true;     // combo đã bị xóa hoặc tắt: bỏ khỏi giỏ
                continue;
            }
            conHop.Add(item);

            var thieu = c.ComboChitiets.FirstOrDefault(x => x.IdsanphamNavigation.Soluongton < x.Soluong * item.Soluong);
            vm.Combos.Add(new GioHangDongCombo
            {
                Idcombo = c.Idcombo,
                Ten = c.Tencombo,
                MoTa = string.Join(" + ", c.ComboChitiets.OrderBy(x => x.IdsanphamNavigation.Tensanpham).Select(x => $"{x.Soluong} {x.IdsanphamNavigation.Tensanpham}")),
                Hinhanh = c.Hinhanh,
                Gia = c.Gia,
                Soluong = item.Soluong,
                Loi = thieu == null ? null : $"Không đủ \"{thieu.IdsanphamNavigation.Tensanpham}\" trong kho để làm {item.Soluong} phần."
            });
        }

        if (coThayDoi)
        {
            LuuCombo(conHop);
            if (!TempData.ContainsKey("Canh"))
                TempData["Canh"] = "Một combo trong giỏ hàng không còn được bán nên đã được bỏ khỏi giỏ.";
        }
    }

    private List<GioHangComboItem> LayCombo() =>
        HttpContext.Session.GetObject<List<GioHangComboItem>>(SessionKeys.GioHangCombo) ?? new List<GioHangComboItem>();

    private void LuuCombo(List<GioHangComboItem> ds) =>
        HttpContext.Session.SetObject(SessionKeys.GioHangCombo, ds);

    // ---------- Hàm phụ ----------

    private List<GioHangItem> LayGio() =>
        HttpContext.Session.GetObject<List<GioHangItem>>(SessionKeys.GioHang) ?? new List<GioHangItem>();

    private void LuuGio(List<GioHangItem> gio) =>
        HttpContext.Session.SetObject(SessionKeys.GioHang, gio);

    /// <summary>
    /// Ghép giỏ trong Session với dữ liệu món trong database (tên, ảnh, giá, tồn kho).
    /// - Món đã hết hàng (hoặc bị xóa) -> bỏ khỏi giỏ.
    /// - Số lượng trong giỏ lớn hơn tồn kho -> hạ xuống bằng số còn lại trong kho.
    /// Có thay đổi nào thì trả coThayDoi = true để báo cho khách biết.
    /// </summary>
    private async Task<(GioHangViewModel Gio, bool CoThayDoi)> TaiGioAsync()
    {
        var gio = LayGio();
        var ids = gio.Select(x => x.Idsanpham).Distinct().ToList();

        var sanPhams = await _db.Sanphams
            .AsNoTracking()
            .Where(s => ids.Contains(s.Idsanpham) && s.Soluongton > 0)
            .ToDictionaryAsync(s => s.Idsanpham);

        var hopLe = new List<GioHangItem>();
        var coThayDoi = false;
        foreach (var x in gio)
        {
            if (!sanPhams.TryGetValue(x.Idsanpham, out var sp))
            {
                coThayDoi = true;      // món đã hết hàng hoặc không còn
                continue;
            }

            if (x.Soluong > sp.Soluongton)
            {
                x.Soluong = sp.Soluongton;   // giỏ đang giữ nhiều hơn số còn trong kho
                coThayDoi = true;
            }
            hopLe.Add(x);
        }
        if (coThayDoi) LuuGio(hopLe);

        var vm = new GioHangViewModel
        {
            Dongs = hopLe.Select(x =>
            {
                var sp = sanPhams[x.Idsanpham];
                return new GioHangDong
                {
                    Idsanpham = sp.Idsanpham,
                    Tensanpham = sp.Tensanpham,
                    Hinhanh = sp.Hinhanh,
                    Gia = sp.Gia,
                    Soluong = x.Soluong
                };
            }).ToList()
        };

        return (vm, coThayDoi);
    }

    /// <summary>Mã đơn dạng 261028-007 = ngày + số thứ tự trong ngày (ngắn gọn để nhân viên gọi mã).</summary>
    private async Task<string> TaoMaDonAsync()
    {
        var homNay = DateTime.Today;
        var ngayMai = homNay.AddDays(1);

        var soDonHomNay = await _db.Donhangs
            .CountAsync(d => d.Thoigiandat >= homNay && d.Thoigiandat < ngayMai);

        return $"{homNay:yyMMdd}-{soDonHomNay + 1:000}";
    }
}
