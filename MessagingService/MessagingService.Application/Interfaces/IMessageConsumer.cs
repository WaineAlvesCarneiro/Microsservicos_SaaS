namespace MessagingService.Application.Interfaces;

public interface IMessageConsumer
{
    Task ConsumeAsync(CancellationToken cancellationToken);
}
