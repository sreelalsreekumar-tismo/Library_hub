using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Isbn)
            .IsRequired()
            .HasMaxLength(13);

        // DAY 3 - unique index = the database itself guarantees no duplicate ISBN, even if two requests race past the validator.
        builder.HasIndex(b => b.Isbn).IsUnique();

        // DAY 3 - AvailableCopies is calculated from the loans, so it must NOT be a column (it would get out of date).
        builder.Ignore(b => b.AvailableCopies);

        builder.HasOne(b => b.Author)
            .WithMany(a => a.Books)
            .HasForeignKey(b => b.AuthorId)
            // DAY 3 - deleting an author deletes their books (books make no sense without an author).
            .OnDelete(DeleteBehavior.Cascade);
    }
}