using Identity.Application.Abstractions;
using MassTransit;

namespace Identity.Infrastructure.Messaging;

public sealed class MassTransitEventPublisher(IPublishEndpoint publishEndpoint) : IEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default)
        where TEvent : class =>
        publishEndpoint.Publish(message, cancellationToken);
}
