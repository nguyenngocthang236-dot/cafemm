using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanCafe.Models;

/// <summary>Đánh giá sao (1-5) của một khách cho một món tùy thích đã được quán duyệt. Mỗi khách một đánh giá / món.</summary>
[Table("cd_recipe_rating")]
public class RecipeRating
{
    [Key, Column("Id")] public int Id { get; set; }
    [Column("UserSavedRecipeId")] public int UserSavedRecipeId { get; set; }
    [Column("CustomerId")] public Guid CustomerId { get; set; }
    [Column("Stars")] public byte Stars { get; set; }
    [Column("CreatedAt", TypeName = "datetime")] public DateTime CreatedAt { get; set; } = DateTime.Now;
    [Column("UpdatedAt", TypeName = "datetime")] public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
