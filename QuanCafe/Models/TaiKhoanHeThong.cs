using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QuanCafe.Models;

[Table("taikhoan_hethong", Schema = "dbo")]
[Index(nameof(TenChuan), IsUnique = true)]
public sealed class TaiKhoanHeThong
{
    [Key] public int Id { get; set; }
    [MaxLength(50)] public string TenDangNhap { get; set; } = "";
    [MaxLength(50)] public string TenChuan { get; set; } = "";
    [MaxLength(20)] public string VaiTro { get; set; } = "";
    [MaxLength(512)] public string MatKhauHash { get; set; } = "";
    [ConcurrencyCheck] public Guid PhienBan { get; set; } = Guid.NewGuid();
}

public partial class AppDbContext
{
    public DbSet<TaiKhoanHeThong> TaiKhoanHeThongs => Set<TaiKhoanHeThong>();
}
