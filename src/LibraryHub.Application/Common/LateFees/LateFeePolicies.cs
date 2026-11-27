using LibraryHub.Domain.Entities;

namespace LibraryHub.Application.Common.LateFees;

// DAY 1 - strategy pattern: two implementations of one interface, picked by name ("keyed services") according to the member's membership.
// They are stateless, so they are registered as keyed SINGLETONS in AddApplication().
public interface ILateFeePolicy
{
    decimal Calculate(Loan loan, DateTime returnedAtUtc);
}

public abstract class PerDayLateFeePolicy : ILateFeePolicy
{
    protected abstract decimal FeePerDay { get; }

    public decimal Calculate(Loan loan, DateTime returnedAtUtc)
    {
        if (returnedAtUtc <= loan.DueAtUtc) return 0m;
        var daysOverdue = (int)Math.Ceiling((returnedAtUtc - loan.DueAtUtc).TotalDays);
        return daysOverdue * FeePerDay;
    }
}

public sealed class StandardLateFeePolicy : PerDayLateFeePolicy
{
    protected override decimal FeePerDay => 1.00m;
}

public sealed class PremiumLateFeePolicy : PerDayLateFeePolicy
{
    protected override decimal FeePerDay => 0.50m;
}

public static class LateFeePolicyKeys
{
    public const string Standard = "standard";
    public const string Premium = "premium";
}
