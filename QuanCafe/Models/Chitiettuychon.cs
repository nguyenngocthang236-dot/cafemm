using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class Chitiettuychon
{
    public int Idchitiettuychon { get; set; }

    public int Idchitiet { get; set; }

    public string Loai { get; set; } = null!;

    public string Ten { get; set; } = null!;

    public decimal Gia { get; set; }

    public virtual Chitietdon IdchitietNavigation { get; set; } = null!;
}
