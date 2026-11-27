using LibraryHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryHub.Infrastructure.Persistence.Configurations;

// DAY 3 - one IEntityTypeConfiguration per entity keeps the Fluent API out of the entity classes (Domain stays free of EF attributes). Loaded by ApplyConfigurationsFromAssembly in LibraryDbContext.
public class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(150);
    }
}
