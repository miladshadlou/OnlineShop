namespace OnlineShop.Application.Abstractions.Messaging;

public interface ICommandHandler<TCommand>
{
    Task Handle(
        TCommand command,
        CancellationToken cancellationToken = default);
}