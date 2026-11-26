using System;
using System.Collections.Generic;

namespace QuanCafe.Models;

public partial class HotroTinnhan
{
    public int Idtinnhan { get; set; }

    public int Idphien { get; set; }

    public int Idban { get; set; }

    public string Nguoigui { get; set; } = null!;

    public string Noidung { get; set; } = null!;

    public DateTime Thoigian { get; set; }

    public bool Dadoc { get; set; }

    public virtual Ban IdbanNavigation { get; set; } = null!;

    public virtual Phiensudungban IdphienNavigation { get; set; } = null!;
}
