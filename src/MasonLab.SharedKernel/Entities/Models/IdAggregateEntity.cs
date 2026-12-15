using System.ComponentModel.DataAnnotations.Schema;
using MasonLab.SharedKernel.Events;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>An <see cref="IdEntity"/> that is an aggregate root: it collects domain events until they are dispatched.</summary>
public abstract class IdAggregateEntity : IdEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <inheritdoc/>
    /// <remarks>Not mapped, so an ORM never stores it.</remarks>
    [NotMapped]
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <inheritdoc/>
    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    /// <inheritdoc/>
    public void ClearDomainEvents() => _domainEvents.Clear();
}
