namespace QuanCafe.Helpers;

/// <summary>Hằng số và hàm dùng chung cho mục "Món tùy thích" (công thức do khách tạo, quán duyệt, khách chấm sao).</summary>
public static class MonTuyThich
{
    /// <summary>Công thức riêng của khách, chưa gửi cho quán.</summary>
    public const string KhongCongKhai = "khongcongkhai";

    /// <summary>Khách đã gửi, đang chờ quán duyệt.</summary>
    public const string ChoDuyet = "choduyet";

    /// <summary>Quán đã duyệt: hiện ở "Món tùy thích" cho mọi khách và cho phép chấm sao.</summary>
    public const string DaDuyet = "daduyet";

    /// <summary>Quán không duyệt (hoặc đã gỡ).</summary>
    public const string TuChoi = "tuchoi";

    /// <summary>Số sao trung bình làm tròn 1 chữ số thập phân (3.46 -> 3.5; 3.45 -> 3.5; 3.44 -> 3.4).</summary>
    public static double LamTronSao(double trungBinh) => Math.Round(trungBinh, 1, MidpointRounding.AwayFromZero);
}
