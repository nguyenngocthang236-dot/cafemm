namespace QuanCafe.Models.ViewModels;

/// <summary>Một combo để hiển thị cho khách ở trang thực đơn.</summary>
public class ComboVm
{
    public int Id { get; set; }
    public string Ten { get; set; } = "";
    public string? MoTa { get; set; }
    public decimal Gia { get; set; }

    /// <summary>Tổng giá lẻ nếu mua riêng từng món (để khách thấy tiết kiệm bao nhiêu).</summary>
    public decimal GiaGoc { get; set; }
    public string? Hinhanh { get; set; }

    /// <summary>Ví dụ: "2 Cà phê đen + 1 Bạc xỉu".</summary>
    public string DanhSachMon { get; set; } = "";

    /// <summary>false khi có món trong combo hết hàng hoặc không đủ số lượng.</summary>
    public bool ConHang { get; set; }

    public decimal TietKiem => GiaGoc > Gia ? GiaGoc - Gia : 0m;
}
