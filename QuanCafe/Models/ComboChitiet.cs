using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class ComboChitiet
{
    public int Idchitiet { get; set; }

    public int Idcombo { get; set; }

    public int Idsanpham { get; set; }

    public int Soluong { get; set; }

    public virtual Combo IdcomboNavigation { get; set; } = null!;

    public virtual Sanpham IdsanphamNavigation { get; set; } = null!;
}
