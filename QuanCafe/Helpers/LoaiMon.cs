using System.Text;
using QuanCafe.Models.ViewModels;

namespace QuanCafe.Helpers;

/// <summary>Một nhóm món cùng loại trên trang khách (ví dụ: Cà phê, Trà...).</summary>
public sealed class NhomMon<T>
{
    /// <summary>Mã dùng làm id cho thẻ HTML / liên kết nhảy tới nhóm (loai-1, loai-2...).</summary>
    public string Id { get; set; } = "";

    /// <summary>Tên loại hiển thị.</summary>
    public string Ten { get; set; } = "";

    public List<T> Mons { get; } = new();
}

/// <summary>
/// Gom các món theo cột sanpham.loai (đúng các loại đang có trong hệ thống) — dùng chung cho trang Thực đơn
/// và trang Tự tạo công thức để hai nơi trông giống hệt nhau.
/// - Các loại chuẩn của trang quản lý được xếp theo đúng thứ tự trong ô chọn "Loại":
///   Cà phê, Trà, Sinh tố, Trà sữa, Matcha, Đá xay, Nước ép, Soda, Bánh ngọt.
/// - Loại khác (nếu quản lý từng nhập loại mới) xếp tiếp theo, theo thứ tự chữ cái.
/// - Món chưa có loại gom vào nhóm "Khác", luôn nằm cuối.
/// - So sánh loại không phân biệt hoa/thường và khoảng trắng thừa, nên "cà phê", "Cà Phê " vẫn về một nhóm.
/// </summary>
public static class LoaiMon
{
    public const string Khac = "Khác";

    private static readonly string[] ThuTuMacDinh = { "Cà phê", "Trà", "Sinh tố", "Trà sữa", "Matcha", "Đá xay", "Nước ép", "Soda", "Bánh ngọt" };

    private static string GonKhoangTrang(string s) =>
        string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Khoa(string? loai)
    {
        if (string.IsNullOrWhiteSpace(loai)) return "";
        return GonKhoangTrang(loai.Normalize(NormalizationForm.FormC)).ToLowerInvariant();
    }

    /// <summary>Gom món của trang Thực đơn (có giá sale).</summary>
    public static List<NhomMon<MonVoiSaleVm>> Nhom(IEnumerable<MonVoiSaleVm> mons) =>
        Nhom(mons, m => m.Mon.Loai);

    public static List<NhomMon<T>> Nhom<T>(IEnumerable<T> mons, Func<T, string?> layLoai)
    {
        var khoaKhac = Khoa(Khac);
        var tenChuan = new Dictionary<string, string>();
        foreach (var ten in ThuTuMacDinh) tenChuan[Khoa(ten)] = ten;

        var theoKhoa = new Dictionary<string, NhomMon<T>>();
        foreach (var item in mons)
        {
            var loai = layLoai(item);
            var khoa = Khoa(loai);
            if (khoa.Length == 0) khoa = khoaKhac;

            if (!theoKhoa.TryGetValue(khoa, out var nhom))
            {
                string hienThi;
                if (khoa == khoaKhac) hienThi = Khac;
                else if (tenChuan.TryGetValue(khoa, out var chuan)) hienThi = chuan;
                else hienThi = GonKhoangTrang(loai!.Normalize(NormalizationForm.FormC));

                nhom = new NhomMon<T> { Ten = hienThi };
                theoKhoa[khoa] = nhom;
            }
            nhom.Mons.Add(item);
        }

        var ketQua = new List<NhomMon<T>>();
        var daXep = new HashSet<string>();

        foreach (var ten in ThuTuMacDinh)
        {
            var khoa = Khoa(ten);
            if (theoKhoa.TryGetValue(khoa, out var nhomChuan))
            {
                ketQua.Add(nhomChuan);
                daXep.Add(khoa);
            }
        }

        var conLai = theoKhoa
            .Where(kv => !daXep.Contains(kv.Key) && kv.Key != khoaKhac)
            .OrderBy(kv => kv.Value.Ten, StringComparer.OrdinalIgnoreCase)
            .Select(kv => kv.Value)
            .ToList();
        ketQua.AddRange(conLai);

        if (theoKhoa.TryGetValue(khoaKhac, out var nhomKhac)) ketQua.Add(nhomKhac);

        for (var i = 0; i < ketQua.Count; i++) ketQua[i].Id = "loai-" + (i + 1);
        return ketQua;
    }
}
