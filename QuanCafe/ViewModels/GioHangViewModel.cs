namespace QuanCafe.ViewModels;

/// <summary>Một dòng trong giỏ hàng khi lưu trong Session: chỉ nhớ món nào, mấy ly.</summary>
public class GioHangItem
{
    public int Idsanpham { get; set; }
    public int Soluong { get; set; }
}

/// <summary>Một combo trong giỏ hàng khi lưu trong Session: chỉ nhớ combo nào, mấy phần (giá luôn lấy lại từ database).</summary>
public class GioHangComboItem
{
    public int Idcombo { get; set; }
    public int Soluong { get; set; }
}

/// <summary>Một dòng giỏ hàng để hiển thị (đã ghép tên, ảnh, giá lấy từ database).</summary>
public class GioHangDong
{
    public int Idsanpham { get; set; }
    public string Tensanpham { get; set; } = "";
    public string? Hinhanh { get; set; }
    public decimal Gia { get; set; }
    public int Soluong { get; set; }

    public decimal ThanhTien => Gia * Soluong;
}

/// <summary>Một món tự tạo (chọn size, đường, đá, topping...) trong giỏ hàng chung.</summary>
public class GioHangDongTuyChinh
{
    public int CustomRecipeId { get; set; }
    public string Ten { get; set; } = "";
    public string? MoTa { get; set; }
    public string? Hinhanh { get; set; }
    public decimal Gia { get; set; }
    public int Soluong { get; set; }

    /// <summary>Có nội dung = món này không còn đặt được (hết hàng, tuỳ chọn bị tắt...), phải xóa mới đặt hàng được.</summary>
    public string? Loi { get; set; }

    public decimal ThanhTien => Gia * Soluong;
}

/// <summary>Một combo trong giỏ hàng chung.</summary>
public class GioHangDongCombo
{
    public int Idcombo { get; set; }
    public string Ten { get; set; } = "";
    public string? MoTa { get; set; }
    public string? Hinhanh { get; set; }
    public decimal Gia { get; set; }
    public int Soluong { get; set; }

    /// <summary>Có nội dung = combo này không còn đủ hàng, phải xóa hoặc giảm mới đặt hàng được.</summary>
    public string? Loi { get; set; }

    public decimal ThanhTien => Gia * Soluong;
}

public class GioHangViewModel
{
    public List<GioHangDong> Dongs { get; set; } = new();
    public List<GioHangDongTuyChinh> TuyChinhs { get; set; } = new();
    public List<GioHangDongCombo> Combos { get; set; } = new();

    public int TongSoLuong => Dongs.Sum(d => d.Soluong) + TuyChinhs.Sum(d => d.Soluong) + Combos.Sum(d => d.Soluong);
    public decimal TongTien => Dongs.Sum(d => d.ThanhTien) + TuyChinhs.Sum(d => d.ThanhTien) + Combos.Sum(d => d.ThanhTien);

    public bool CoDong => Dongs.Count > 0 || TuyChinhs.Count > 0 || Combos.Count > 0;
    public bool CoLoi => TuyChinhs.Any(d => d.Loi != null) || Combos.Any(d => d.Loi != null);
}
