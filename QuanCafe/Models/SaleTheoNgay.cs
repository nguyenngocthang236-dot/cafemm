using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class SaleTheoNgay
{
    public int IdsaleTheoNgay { get; set; }

    public int Idsanpham { get; set; }

    public decimal PhantramGiam { get; set; }

    public DateTime ThoigianBatdau { get; set; }

    public DateTime ThoigianKetthuc { get; set; }

    public string Trangthai { get; set; } = null!;

    public DateTime Thoigiantao { get; set; }

    public virtual Sanpham IdsanphamNavigation { get; set; } = null!;
}
