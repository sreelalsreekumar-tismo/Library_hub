using LibraryHub.Application.Abstractions.Persistence;
using MediatR;

namespace LibraryHub.Application.Common.Behaviors;

// DAY 4 - only for ITransactionalCommand (the where-constraint means queries never get a transaction). Begin -> handler -> SaveChanges -> Commit.
// If the handler throws, the transaction is disposed without Commit = rollback, so nothing is half-saved.
public sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull, ITransactionalCommand
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        await using var tx = await unitOfWork.BeginTransactionAsync(ct);
        var response = await next(ct);      // if this throws, tx is disposed without commit => rollback
        await unitOfWork.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return response;
    }
}
