using System;

namespace QuanCafe.Models;

/// <summary>
/// Một lựa chọn tuỳ chọn cho món uống: Size (M/L), Đường (50/75/100%), Đá (nhiều/ít),
/// Sữa (vừa đủ/nhiều), hoặc Topping. 4 nhóm đầu là cố định (quản lý chỉ sửa được giá);
/// nhóm "topping" do quản lý tự thêm/sửa/xoá tuỳ ý ở trang /Topping.
/// </summary>
public partial class Tuychonmon
{
    public int Idtuychon { get; set; }

    /// <summary>"size" | "duong" | "da" | "sua" | "topping".</summary>
    public string Loai { get; set; } = "";

    public string Ten { get; set; } = "";

    /// <summary>Phụ thu khi khách chọn mục này (0 = không cộng thêm tiền).</summary>
    public decimal Gia { get; set; }

    /// <summary>Lựa chọn mặc định của nhóm (chỉ có ý nghĩa với size/duong/da/sua).</summary>
    public bool Macdinh { get; set; }

    /// <summary>true = đang cho khách chọn; false = tạm ẩn (chỉ áp dụng thực tế cho topping).</summary>
    public bool Dangban { get; set; } = true;

    public int Thutu { get; set; }
}
