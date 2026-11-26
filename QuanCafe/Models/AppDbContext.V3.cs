using Microsoft.EntityFrameworkCore;

namespace QuanCafe.Models;

// Rating dùng entity riêng; Combo và KhoTien dùng entity scaffold chính thức trong AppDbContext.cs.
public partial class AppDbContext
{
    public virtual DbSet<RecipeRating> RecipeRatings { get; set; } = null!;
}
