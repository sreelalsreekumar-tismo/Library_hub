using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.BorrowedAtUtc).IsRequired();
        builder.Property(l => l.DueAtUtc).IsRequired();
        builder.Property(l => l.Fee).IsRequired();

        builder.HasOne(l => l.Book)
            .WithMany(b => b.Loans)
            .HasForeignKey(l => l.BookId)
            // DAY 3 - Restrict: a book/member that has loans cannot be deleted, so loan history is never lost by accident.
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Member)
            .WithMany(m => m.Loans)
            .HasForeignKey(l => l.MemberId)
            // DAY 3 - Restrict: a book/member that has loans cannot be deleted, so loan history is never lost by accident.
            .OnDelete(DeleteBehavior.Restrict);
    }
}