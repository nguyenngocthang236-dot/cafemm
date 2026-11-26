using Microsoft.EntityFrameworkCore;
using QuanCafe.Models;

namespace QuanCafe.Helpers;

/// <summary>
/// Tin nhắn TỰ ĐỘNG gửi tới khung chat "Hỗ trợ" của khách (nhận đơn, xong món, chuẩn bị phục vụ...).
///
/// - Ghi vào bảng hotro_tinnhan với nguoigui = 'quanly' (CHECK constraint của database chỉ cho 'khach' | 'quanly'),
///   nên bên khách hiện như tin của nhân viên, có số đỏ "chưa đọc" trên nút Hỗ trợ.
/// - Chỉ THÊM vào DbContext, KHÔNG gọi SaveChanges: nhờ vậy tin nhắn được lưu cùng một lần SaveChanges
///   với thay đổi trạng thái đơn/món (cùng thành công hoặc cùng thất bại, không bao giờ lệch).
/// - Chỉ gửi khi phiên của bàn còn mở (khách còn ngồi bàn); phiên đã đóng thì khách không còn xem được.
/// - Chống gửi trùng: cùng nội dung, cùng phiên, trong 30 giây thì bỏ qua (bấm đúp, hai máy bấm cùng lúc).
/// </summary>
public static class ThongBaoKhach
{
    private const int NoiDungToiDa = 500;   // khớp cột noidung nvarchar(500)
    private static readonly TimeSpan CuaSoChongTrung = TimeSpan.FromSeconds(30);

    /// <returns>true nếu đã thêm tin (caller phải SaveChanges); false nếu bỏ qua.</returns>
    public static async Task<bool> ThemAsync(AppDbContext db, int idPhien, int idBan, string noiDung)
    {
        noiDung = (noiDung ?? "").Trim();
        if (noiDung.Length == 0) return false;
        if (noiDung.Length > NoiDungToiDa) noiDung = noiDung.Substring(0, NoiDungToiDa);

        var phienConMo = await db.Phiensudungbans.AsNoTracking()
            .AnyAsync(p => p.Idphien == idPhien && p.Idban == idBan && p.Trangthai == PhienBan.DangMo);
        if (!phienConMo) return false;

        var moc = DateTime.Now - CuaSoChongTrung;
        var daGui = await db.HotroTinnhans.AsNoTracking()
            .AnyAsync(t => t.Idphien == idPhien && t.Nguoigui == "quanly" && t.Noidung == noiDung && t.Thoigian > moc);
        if (daGui) return false;

        db.HotroTinnhans.Add(new HotroTinnhan
        {
            Idphien = idPhien,
            Idban = idBan,
            Nguoigui = "quanly",
            Noidung = noiDung,
            Thoigian = DateTime.Now,
            Dadoc = false
        });
        return true;
    }
}
