using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Data;

public sealed class ExpenseDbContext(DbContextOptions<ExpenseDbContext> options)
    : DbContext(options)
{
    public DbSet<Expense> Expenses => Set<Expense>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var expense = modelBuilder.Entity<Expense>();
        expense.HasKey(x => x.Id);
        expense.Property(x => x.Title).HasMaxLength(120).IsRequired();
        expense.Property(x => x.Category).HasMaxLength(40).IsRequired();
        expense.Property(x => x.Amount).HasPrecision(18, 2);
        expense.HasIndex(x => x.SpentAt);
        expense.HasIndex(x => x.Category);
    }
}
