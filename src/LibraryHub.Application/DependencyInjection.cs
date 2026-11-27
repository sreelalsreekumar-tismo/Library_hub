using FluentValidation;
using LibraryHub.Application.Common.Behaviors;
using LibraryHub.Application.Common.LateFees;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryHub.Application;

// DAY 4 - the one place where MediatR, the behaviors and the validators are wired up. Called from Program.cs.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            // DAY 4 - Order matters (first registered = outermost): Logging sees everything, including failures; Validation rejects bad input BEFORE a database transaction is opened;
            // Transaction wraps only the handler. Registering them in another order would open transactions for invalid requests or hide validation time from the log.
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        // DAY 1 - keyed singletons: two implementations of ILateFeePolicy chosen by key.
        services.AddKeyedSingleton<ILateFeePolicy, StandardLateFeePolicy>(LateFeePolicyKeys.Standard);
        services.AddKeyedSingleton<ILateFeePolicy, PremiumLateFeePolicy>(LateFeePolicyKeys.Premium);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
