# API reference

_Step 5 of 6 in the [reading order](README.md#reading-order)._

Every public type in the package. Interfaces are in `MasonLab.SharedKernel.Entities.Interfaces`, abstract base classes in
`MasonLab.SharedKernel.Entities.Models`, the `WithId` extension in `MasonLab.SharedKernel.Entities.Extensions`, and
event types in `MasonLab.SharedKernel.Events`. It depends on nothing outside the .NET base library
(`[NotMapped]` comes from `System.ComponentModel.DataAnnotations.Schema`, part of the base library).

## Interfaces

```mermaid
classDiagram
    direction LR
    class IIdEntity {
        Guid Id
    }
    class IBaseEntity {
        bool IsDeleted
        bool IsDefault
    }
    class IAuditableEntity {
        string CreatedBy
        DateTime CreatedAt
        string? UpdatedBy
        DateTime? UpdatedAt
        string? DeletedBy
        DateTime? DeletedAt
    }
    class IBaseIdEntity
    class IBaseAuditableEntity
    class IEntity
    class IAppendOnly
    class IHasDomainEvents {
        DomainEvents
        RaiseDomainEvent(event)
        ClearDomainEvents()
    }
    class IDomainEvent
    class IInlineDomainEvent

    IBaseIdEntity --|> IBaseEntity
    IBaseIdEntity --|> IIdEntity
    IBaseAuditableEntity --|> IBaseEntity
    IBaseAuditableEntity --|> IAuditableEntity
    IEntity --|> IIdEntity
    IEntity --|> IBaseEntity
    IEntity --|> IAuditableEntity
    IInlineDomainEvent --|> IDomainEvent
    IHasDomainEvents ..> IDomainEvent
```

## Base classes

| Class | Implements | Use for |
| --- | --- | --- |
| `IdEntity` | `IIdEntity` | An entity with only an id. |
| `BaseEntity` | `IBaseEntity` | Soft delete and default flag, no id (keyed some other way). |
| `AuditableEntity` | `IAuditableEntity` | Audit fields only. |
| `BaseIdEntity` | `IBaseIdEntity` | Id, soft delete, default flag. |
| `BaseAuditableEntity` | `IBaseAuditableEntity` | Soft delete, default flag, audit fields. |
| `Entity` | `IEntity` | Everything: id, soft delete, default flag, audit fields. |
| `AggregateEntity` | `Entity`, `IHasDomainEvents` | A full aggregate root that raises events. |
| `IdAggregateEntity` | `IdEntity`, `IHasDomainEvents` | A lean aggregate root with only an id. |
| `HasDomainEventsBase` | `IHasDomainEvents` | Event collection for a class that cannot inherit the aggregates. |

## Behaviour you can rely on

- **Interfaces drive infrastructure.** Interceptors and queries look for `IAuditableEntity`, `IBaseEntity` and
  `IHasDomainEvents`, never for a base class. An app's own entities and a package's entities are treated the same.
- **Domain code does not know the user.** `CreatedBy` defaults to an empty string and is filled on save.
- **Ids are time-ordered.** `Guid.CreateVersion7()` sorts by creation time, which keeps database indexes compact.
- **Events are never stored.** `DomainEvents` carries `[NotMapped]` on the aggregates.

---

<!-- nav -->
- Previous: [Raise and dispatch domain events](flows/domain-events.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
