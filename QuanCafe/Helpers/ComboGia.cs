namespace QuanCafe.Helpers;

/// <summary>Một dòng chi tiết đơn được tách ra từ combo: món nào, bao nhiêu phần, giá mỗi phần (đồng, số nguyên).</summary>
public sealed record DongTuCombo(int IdSanPham, int SoLuong, decimal DonGia);

/// <summary>
/// Tách combo thành các dòng chi tiết đơn (chitietdon) mà TỔNG TIỀN KHỚP TUYỆT ĐỐI với giá combo.
///
/// - Giá combo của cả (số combo) được chia cho từng món theo tỷ lệ "giá lẻ x số lượng" của món đó.
/// - Giá mỗi phần luôn là số nguyên đồng. Nếu chia không tròn, một phần số phần của món đó tính thêm 1 đồng
///   (tách thành hai dòng: một dòng giá u, một dòng giá u+1) nên cộng lại vẫn đúng từng đồng.
/// - Món cuối cùng nhận phần dư của phép làm tròn xuống ở các món trước.
/// Nhân viên và dashboard thấy từng món trong combo để làm; doanh thu = giá combo.
/// </summary>
public static class ComboGia
{
    public static List<DongTuCombo> TachDong(
        decimal giaCombo, int soCombo, IReadOnlyList<(int IdSanPham, int SoLuong, decimal GiaLe)> thanhPhan)
    {
        var ketQua = new List<DongTuCombo>();
        if (soCombo <= 0 || thanhPhan.Count == 0 || giaCombo < 0) return ketQua;

        var tong = giaCombo * soCombo;

        // Trọng số mỗi combo: giá lẻ x số lượng; nếu mọi món đều giá 0 thì chia theo số lượng.
        var trongSo = thanhPhan.Select(t => t.GiaLe * t.SoLuong).ToList();
        if (trongSo.Sum() <= 0) trongSo = thanhPhan.Select(t => (decimal)t.SoLuong).ToList();
        var tongTrongSo = trongSo.Sum();

        decimal daChia = 0;
        for (var i = 0; i < thanhPhan.Count; i++)
        {
            var (idSanPham, soLuong, _) = thanhPhan[i];
            var phan = i == thanhPhan.Count - 1
                ? tong - daChia
                : Math.Floor(tong * trongSo[i] / tongTrongSo);
            daChia += phan;

            var soPhan = soLuong * soCombo;
            var donGia = Math.Floor(phan / soPhan);
            var du = (int)(phan - donGia * soPhan);          // 0 <= du < soPhan

            if (soPhan - du > 0) ketQua.Add(new DongTuCombo(idSanPham, soPhan - du, donGia));
            if (du > 0) ketQua.Add(new DongTuCombo(idSanPham, du, donGia + 1));
        }
        return ketQua;
    }
}
