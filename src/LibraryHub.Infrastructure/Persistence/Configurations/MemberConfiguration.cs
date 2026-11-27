using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(200);

        // DAY 3 - email is the member identity (later used for login), so it must be unique.
        builder.HasIndex(m => m.Email).IsUnique();

        // DAY 3 - stored as text ("Premium") so the DB is readable and re-ordering the enum does not corrupt data.
        builder.Property(m => m.Membership).HasConversion<string>();

        // DAY 3 (R7) - Role stored as text; PasswordHash is required (never plain text).
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.PasswordHash).IsRequired().HasMaxLength(500);

        builder.Ignore(m => m.ActiveLoanCount);
        builder.Ignore(m => m.CanBorrowMore);

        builder.HasMany(m => m.Loans)
            .WithOne(l => l.Member)
            .HasForeignKey(l => l.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}