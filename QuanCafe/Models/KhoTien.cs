using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class KhoTien
{
    public int Idkho { get; set; }

    public decimal Sotien { get; set; }

    public DateTime Thoigian { get; set; }

    public string? Ghichu { get; set; }
}
