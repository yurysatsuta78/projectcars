using Catalog.Application.Abstractions;
using MassTransit;

namespace Catalog.Infrastructure.Messaging;

public sealed class MassTransitCatalogEventPublisher(IPublishEndpoint publishEndpoint) : ICatalogEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default)
        where TEvent : class =>
        publishEndpoint.Publish(message, cancellationToken);
}
