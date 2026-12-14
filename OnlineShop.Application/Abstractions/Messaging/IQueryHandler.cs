namespace OnlineShop.Application.Abstractions.Messaging;

public interface IQueryHandler<TQuery, TResult>
{
    Task<TResult> Handle(
        TQuery query,
        CancellationToken cancellationToken = default);
}