using Microsoft.EntityFrameworkCore;
using QuanCafe.Models;

namespace QuanCafe.Helpers;

/// <summary>Kết quả của việc thử đóng bàn.</summary>
/// <param name="DaDong">true: phiên của bàn vừa được đóng (caller phải SaveChanges).</param>
/// <param name="ConDonChuaTra">Còn đơn (chưa hủy) chưa thanh toán nên chưa đóng.</param>
/// <param name="ConDonChuaGiao">Còn đơn (chưa hủy) chưa giao xong nên chưa đóng.</param>
public sealed record KetQuaDongBan(bool DaDong, bool ConDonChuaTra, bool ConDonChuaGiao);

/// <summary>
/// Đóng bàn (đóng phiên sử dụng bàn) sau khi khách đã trả tiền.
///
/// QUY TẮC (một chỗ duy nhất, mọi nơi cùng gọi hàm này):
///   Phiên của bàn chỉ được đóng khi: có ít nhất một đơn chưa hủy, MỌI đơn chưa hủy đều đã thanh toán,
///   VÀ mọi đơn chưa hủy đều đã giao xong.
///   - Chưa thanh toán đủ  -> bàn còn mở (khách còn nợ tiền).
///   - Đã trả tiền nhưng đồ uống chưa giao xong (khách trả trước) -> vẫn mở để khách còn nhận được
///     thông báo "đã tạo xong món", "chuẩn bị phục vụ"; giao xong đơn cuối cùng thì bàn tự đóng.
///   Gọi hàm này sau MỖI thao tác có thể làm đủ điều kiện: ghi nhận thanh toán, xác nhận giao, hủy đơn.
///
/// Đóng bàn = phiên.trangthai 'dadong' + ghi giờ kết thúc + bàn.trangthai 'chodon' (cùng quy ước với
/// luồng khách tự thanh toán cuối ở ThanhToanController). Giá trị đều nằm trong CHECK constraint của database.
///
/// Hàm chỉ sửa dữ liệu trong DbContext, KHÔNG SaveChanges: caller lưu (trong cùng giao dịch với thao tác của nó).
/// Gọi sau khi thay đổi của đơn đã được SaveChanges (hoặc đơn đang được theo dõi bởi DbContext này).
/// </summary>
public static class PhienBan
{
    public const string DangMo = "dangmo";
    public const string DaDong = "dadong";
    public const string BanChoDon = "chodon";

    public static async Task<KetQuaDongBan> DongNeuXongAsync(AppDbContext db, int idPhien)
    {
        var phien = await db.Phiensudungbans.FirstOrDefaultAsync(p => p.Idphien == idPhien);
        if (phien == null || phien.Trangthai != DangMo)
            return new KetQuaDongBan(false, false, false);

        var dons = await db.Donhangs
            .Include(d => d.Idthanhtoans)
            .Where(d => d.Idphien == idPhien)
            .ToListAsync();

        var conHieuLuc = dons.Where(d => !DonHangStatus.IsCancelled(d.Trangthai)).ToList();
        if (conHieuLuc.Count == 0)
            return new KetQuaDongBan(false, false, false);

        var chuaTra = conHieuLuc.Any(d => !DaThanhToan(d));
        var chuaGiao = conHieuLuc.Any(d => !DonHangStatus.IsCompleted(d.Trangthai));
        if (chuaTra || chuaGiao)
            return new KetQuaDongBan(false, chuaTra, chuaGiao);

        phien.Trangthai = DaDong;
        phien.Thoigianketthuc = DateTime.Now;

        // Chỉ đưa bàn về "chờ dọn" khi không còn phiên nào khác của bàn này đang mở.
        var conPhienMoKhac = await db.Phiensudungbans
            .AnyAsync(p => p.Idban == phien.Idban && p.Idphien != phien.Idphien && p.Trangthai == DangMo);
        if (!conPhienMoKhac)
        {
            var ban = await db.Bans.FirstOrDefaultAsync(b => b.Idban == phien.Idban);
            if (ban != null) ban.Trangthai = BanChoDon;
        }

        return new KetQuaDongBan(true, false, false);
    }

    private static bool DaThanhToan(Donhang d) =>
        DonHangStatus.IsPaid(d.Trangthaithanhtoan)
        || d.Idthanhtoans.Any(t => t.Trangthai == DonHangStatus.ThanhToanHoanTat);
}
