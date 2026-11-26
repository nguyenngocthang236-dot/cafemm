using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanCafe.Helpers;
using QuanCafe.Models;
using QuanCafe.Models.ViewModels;
using QuanCafe.ViewModels;

namespace QuanCafe.Controllers;

public class MenuController : KhachController
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<MenuController> _logger;

    public MenuController(AppDbContext db, IWebHostEnvironment env, ILogger<MenuController> logger) : base(db)
    {
        _env = env;
        _logger = logger;
    }

    // GET /  hoặc  /Menu   -> trang chào mừng + danh sách món
    public async Task<IActionResult> Index()
    {
        // Hiện TẤT CẢ món; món hết hàng (tồn kho = 0) vẫn hiện nhưng gắn nhãn "Hết hàng" và không bấm vào được.
        var sanPhams = await _db.Sanphams
            .AsNoTracking()
            .OrderBy(s => s.Idsanpham)
            .ToListAsync();

        // Lấy các sale đang chạy (thời gian hiện tại nằm trong khoảng sale)
        var now = DateTime.Now;
        Dictionary<int, decimal> saleDangChay = new();

        try
        {
            var sales = await _db.SaleTheoNgays
                .AsNoTracking()
                .Where(s => s.ThoigianBatdau <= now && s.ThoigianKetthuc >= now)
                .ToListAsync();

            // Nếu một món có nhiều sale đang chạy thì lấy cái giảm nhiều nhất
            foreach (var s in sales)
                if (!saleDangChay.ContainsKey(s.Idsanpham) || s.PhantramGiam > saleDangChay[s.Idsanpham])
                    saleDangChay[s.Idsanpham] = s.PhantramGiam;
        }
        catch
        {
            // Bảng sale chưa tồn tại → bỏ qua, hiện giá gốc bình thường
        }

        var vm = sanPhams.Select(sp => new MonVoiSaleVm
        {
            Mon = sp,
            PhanTramGiam = saleDangChay.TryGetValue(sp.Idsanpham, out var ptg) ? ptg : 0
        }).ToList();

        // Quảng cáo (nếu quản lý có nhập) và combo đang bán. Không có thì giao diện giữ nguyên như cũ.
        ViewBag.QuangCao = QuangCao.Doc(_env);
        ViewBag.Combos = await TaiComboAsync();

        return View(vm);
    }

    /// <summary>
    /// Combo đang bật, kèm tình trạng còn hàng. Lỗi đọc combo (ví dụ bảng chưa được tạo) chỉ ghi log và bỏ qua
    /// để không làm hỏng cả trang thực đơn.
    /// </summary>
    private async Task<List<ComboVm>> TaiComboAsync()
    {
        try
        {
            var combos = await _db.Combos.AsNoTracking()
                .Include(c => c.ComboChitiets).ThenInclude(x => x.IdsanphamNavigation)
                .Where(c => c.Hoatdong)
                .OrderBy(c => c.Gia).ThenBy(c => c.Idcombo)
                .ToListAsync();

            return combos
                .Where(c => c.ComboChitiets.Count > 0)
                .Select(c => new ComboVm
                {
                    Id = c.Idcombo,
                    Ten = c.Tencombo,
                    MoTa = c.Mota,
                    Gia = c.Gia,
                    GiaGoc = c.ComboChitiets.Sum(x => x.IdsanphamNavigation.Gia * x.Soluong),
                    Hinhanh = c.Hinhanh,
                    DanhSachMon = string.Join(" + ",
                        c.ComboChitiets.OrderBy(x => x.IdsanphamNavigation.Tensanpham).Select(x => $"{x.Soluong} {x.IdsanphamNavigation.Tensanpham}")),
                    ConHang = c.ComboChitiets.All(x => x.IdsanphamNavigation.Soluongton >= x.Soluong)
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không đọc được danh sách combo cho trang thực đơn");
            return new List<ComboVm>();
        }
    }

    // GET /Menu/ChiTiet/5   -> trang riêng của một món
    public async Task<IActionResult> ChiTiet(int id)
    {
        var sanPham = await _db.Sanphams
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Idsanpham == id);

        if (sanPham == null) return RedirectToAction(nameof(Index));

        // Lấy sale đang chạy cho món này (nếu có)
        var now = DateTime.Now;
        decimal phanTramGiam = 0;
        try
        {
            var sale = await _db.SaleTheoNgays
                .AsNoTracking()
                .Where(s => s.Idsanpham == id && s.ThoigianBatdau <= now && s.ThoigianKetthuc >= now)
                .OrderByDescending(s => s.PhantramGiam)
                .FirstOrDefaultAsync();
            if (sale != null) phanTramGiam = sale.PhantramGiam;
        }
        catch { }

        // Số lượng khách còn có thể thêm = min(20, tồn kho) trừ phần đã có trong giỏ
        var trongGio = HttpContext.Session.GetObject<List<GioHangItem>>(SessionKeys.GioHang)?
            .Where(x => x.Idsanpham == id)
            .Sum(x => x.Soluong) ?? 0;

        // Nút "Tự tạo món" luôn hiện cho món còn hàng; trang TuyChinh/Tao sẽ báo rõ nếu món chưa được cấu hình.
        ViewBag.TuyChinh = sanPham.Soluongton > 0;

        ViewBag.PhanTramGiam = phanTramGiam;
        ViewBag.ToiDaGoi = Math.Max(0, Math.Min(GioHangController.SoLuongToiDa, sanPham.Soluongton) - trongGio);

        // Tuỳ chọn Size/Đường/Đá/Sữa/Topping cho món: chỉ lấy các mục quản lý đang cho bán.
        ViewBag.TuyChons = await _db.Tuychonmons.AsNoTracking()
            .Where(t => t.Dangban)
            .OrderBy(t => t.Loai).ThenBy(t => t.Thutu).ThenBy(t => t.Idtuychon)
            .ToListAsync();

        return View(sanPham);
    }
}
