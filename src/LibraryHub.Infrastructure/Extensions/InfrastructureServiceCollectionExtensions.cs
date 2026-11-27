using LibraryHub.Application.Abstractions;
using LibraryHub.Infrastructure.Authentication;
using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Domain.Entities;
using LibraryHub.Infrastructure.Persistence;
using LibraryHub.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Infrastructure.Extensions;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // DAY 3 - AddDbContext registers the context as Scoped (one per request). Singleton would share one non-thread-safe context between all requests.
        services.AddDbContext<LibraryDbContext>((sp, options) =>
        {
            options.UseSqlite(configuration.GetConnectionString("Default"));
            options.UseSeeding((db, _) => LibraryDbContextSeeder.Seed((LibraryDbContext)db));
            options.UseAsyncSeeding(async (db, _, ct) =>
                await LibraryDbContextSeeder.SeedAsync((LibraryDbContext)db, ct));
        });

        // DAY 3 - IMPORTANT: resolve the SAME context instance. "AddScoped<IUnitOfWork, LibraryDbContext>()" would create a second context, and SaveChanges on it would save nothing.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<LibraryDbContext>());

        // DAY 3 - repository interfaces live in Application (the inner layer) and are implemented here, so Application does not depend on EF Core (dependency inversion).
        // DAY 3 (R7) - JWT settings validated at startup; hasher and token generator implement the Application interfaces.
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddScoped<IPasswordHasher, LibraryHub.Infrastructure.Authentication.PasswordHasher>();
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IRepository<Author>, Repository<Author>>();

        return services;
    }
}