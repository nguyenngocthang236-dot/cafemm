using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class Combo
{
    public int Idcombo { get; set; }

    public string Tencombo { get; set; } = null!;

    public string? Mota { get; set; }

    public decimal Gia { get; set; }

    public string? Hinhanh { get; set; }

    public bool Hoatdong { get; set; }

    public DateTime Thoigiantao { get; set; }

    public virtual ICollection<ComboChitiet> ComboChitiets { get; set; } = new List<ComboChitiet>();
}
