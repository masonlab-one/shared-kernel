using MasonLab.SharedKernel.Events;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Hands the domain events of one committed save to your application: an in-process mediator, a message bus with an
/// outbox, or plain handlers. Resolved from a new service scope for every save that raised events.
/// </summary>
public interface IDomainEventDispatcher
{
    /// <summary>Dispatches the events raised by the entities of one save, in the order they were raised.</summary>
    /// <param name="domainEvents">The events; never empty. <see cref="IInlineDomainEvent"/> marks the ones to handle at once.</param>
    /// <param name="cancellationToken">The save's cancellation token.</param>
    /// <returns>A task that completes when the events are dispatched.</returns>
    Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken);
}
