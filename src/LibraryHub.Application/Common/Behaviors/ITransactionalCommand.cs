namespace LibraryHub.Application.Common.Behaviors;

/// <summary>Marker: the command changes data and must run inside a transaction.</summary>
// DAY 4 - marker interface: "this request changes data". The TransactionBehavior only applies to requests that carry it.
public interface ITransactionalCommand;
