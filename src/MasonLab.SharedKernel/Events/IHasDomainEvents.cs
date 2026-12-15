namespace MasonLab.SharedKernel.Events;

/// <summary>An object that collects domain events until a dispatcher reads and clears them.</summary>
public interface IHasDomainEvents
{
    /// <summary>The events raised and not yet dispatched, oldest first.</summary>
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    /// <summary>Adds <paramref name="domainEvent"/> to <see cref="DomainEvents"/>.</summary>
    /// <param name="domainEvent">The event.</param>
    void RaiseDomainEvent(IDomainEvent domainEvent);

    /// <summary>Removes every event, once they are dispatched.</summary>
    void ClearDomainEvents();
}
