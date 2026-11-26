using Microsoft.EntityFrameworkCore;

// Ánh xạ tùy chọn món tập trung ở đây; Chitiettuychons đã khai báo trong AppDbContext.cs.
namespace QuanCafe.Models;

public partial class AppDbContext
{
    public virtual DbSet<Tuychonmon> Tuychonmons { get; set; } = null!;
}

/// <summary>Fluent API cho 2 bảng trong Migrations/AddTuyChonMon.sql.</summary>
public static class TuyChonModelConfiguration
{
    public static ModelBuilder ConfigureTuyChonModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tuychonmon>(e =>
        {
            e.HasKey(x => x.Idtuychon).HasName("PK__tuychonmon");
            e.ToTable("tuychonmon");

            e.Property(x => x.Idtuychon).HasColumnName("idtuychon");
            e.Property(x => x.Loai).HasMaxLength(10).IsUnicode(false).HasColumnName("loai");
            e.Property(x => x.Ten).HasMaxLength(100).HasColumnName("ten");
            e.Property(x => x.Gia).HasColumnType("decimal(12, 0)").HasColumnName("gia");
            e.Property(x => x.Macdinh).HasColumnName("macdinh");
            e.Property(x => x.Dangban).HasColumnName("dangban");
            e.Property(x => x.Thutu).HasColumnName("thutu");
        });

        modelBuilder.Entity<Chitiettuychon>(e =>
        {
            e.HasKey(x => x.Idchitiettuychon).HasName("PK__chitiettuychon");
            e.ToTable("chitiettuychon");

            e.HasIndex(x => x.Idchitiet, "IX_chitiettuychon_idchitiet");

            e.Property(x => x.Idchitiettuychon).HasColumnName("idchitiettuychon");
            e.Property(x => x.Idchitiet).HasColumnName("idchitiet");
            e.Property(x => x.Loai).HasMaxLength(10).IsUnicode(false).HasColumnName("loai");
            e.Property(x => x.Ten).HasMaxLength(100).HasColumnName("ten");
            e.Property(x => x.Gia).HasColumnType("decimal(12, 0)").HasColumnName("gia");

            e.HasOne(x => x.IdchitietNavigation).WithMany(d => d.Chitiettuychons)
                .HasForeignKey(x => x.Idchitiet)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK__chitiettuychon__idchitiet");
        });

        return modelBuilder;
    }
}
