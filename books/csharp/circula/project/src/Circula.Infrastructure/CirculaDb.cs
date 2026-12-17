using Circula.Domain.Catalog;
using Circula.Domain.Circulation;
using Microsoft.EntityFrameworkCore;

namespace Circula.Infrastructure;

public sealed class CirculaDb(DbContextOptions<CirculaDb> options) : DbContext(options)
{
    public const string ActiveLoanIndex = "ux_loans_active_book";
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var book = model.Entity<Book>();
        book.ToTable("books");
        book.HasKey(item => item.Id);
        book.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        book.Property(item => item.Title).HasColumnName("title").HasMaxLength(200).IsRequired();

        var loan = model.Entity<Loan>();
        loan.ToTable("loans", table => table.HasCheckConstraint(
            "ck_loans_return_after_borrow", "returned_at >= borrowed_at"));
        loan.HasKey(item => item.Id);
        loan.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        loan.Property(item => item.BookId).HasColumnName("book_id");
        loan.Property(item => item.MemberCode).HasColumnName("member_code").HasMaxLength(30).IsRequired();
        loan.Property(item => item.BorrowedAt).HasColumnName("borrowed_at").HasPrecision(6);
        loan.Property(item => item.ReturnedAt).HasColumnName("returned_at").HasPrecision(6);
        loan.Ignore(item => item.IsActive);
        loan.HasOne<Book>().WithMany().HasForeignKey(item => item.BookId)
            .OnDelete(DeleteBehavior.Restrict);
        loan.HasIndex(item => item.BookId, ActiveLoanIndex)
            .HasDatabaseName(ActiveLoanIndex).IsUnique().HasFilter("returned_at IS NULL");
        loan.HasIndex(item => item.BookId, "ix_loans_book")
            .HasDatabaseName("ix_loans_book");
        loan.HasIndex(item => item.BorrowedAt)
            .HasDatabaseName("ix_loans_borrowed_at");
    }
}
