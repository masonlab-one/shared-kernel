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

## EF Core package

`MasonLab.SharedKernel.EntityFrameworkCore`, namespace `MasonLab.SharedKernel.EntityFrameworkCore`. EF Core 10 on
net10.0, EF Core 11 on net11.0.

| Type or method | What it does |
| --- | --- |
| `AuditableSaveChangesInterceptor(TimeProvider, IAuditActorAccessor?)` | On save: `CreatedAt` when unset (Added), `UpdatedAt` (Modified), `DeletedAt` when `IsDeleted` turns true; with an actor, also `CreatedBy` when empty, `UpdatedBy` and `DeletedBy` unless the save sets them. Sync and async saves. The `(TimeProvider)` overload stamps times only. |
| `IAuditActorAccessor` | Yours to implement, as a singleton: `string? CurrentActor`, read once per save; null or empty leaves the `*By` members alone. |
| `AppendOnlyInterceptor.Instance` | On save: throws `InvalidOperationException` when an `IAppendOnly` entry is Modified or Deleted, after logging each one at Error (event id 1). |
| `DomainEventDispatchInterceptor(IServiceScopeFactory)` | On `SaveChangesAsync`: clears the events off every `IHasDomainEvents` entry, then after the save calls `IDomainEventDispatcher.DispatchAsync` from a new scope. Dropped when the save fails or is cancelled. |
| `IDomainEventDispatcher` | Yours to implement: `Task DispatchAsync(IReadOnlyList<IDomainEvent>, CancellationToken)`. Events arrive in the order raised, never an empty list. |
| `services.AddAuditableSaveChangesInterceptor()` | Registers the audit interceptor as a singleton, and `TimeProvider.System` when no `TimeProvider` is registered. Uses a registered `IAuditActorAccessor`. |
| `services.AddAuditableSaveChangesInterceptor<TAccessor>()` | Same, and registers `TAccessor` as the singleton `IAuditActorAccessor`. |
| `services.AddDomainEventDispatch<TDispatcher>()` | Registers the dispatch interceptor (singleton) and your dispatcher (scoped). |
| `options.AddAuditableInterceptor(provider)` | Attaches the registered audit interceptor and the append-only guard. |
| `options.AddAuditableInterceptor(timeProvider)` | Same, without dependency injection. |
| `options.AddAppendOnlyInterceptor()` | Attaches only the append-only guard. |
| `options.AddDomainEventInterceptor(provider)` | Attaches the registered dispatch interceptor. |

All three interceptors are stateless or keep per-save state keyed by context, so one instance serves every context,
pooled ones included.

## Behaviour you can rely on

- **Interfaces drive infrastructure.** Interceptors and queries look for `IAuditableEntity`, `IBaseEntity` and
  `IHasDomainEvents`, never for a base class. An app's own entities and a package's entities are treated the same.
- **Domain code does not know the user.** `CreatedBy` defaults to an empty string; the interceptor fills it from an
  `IAuditActorAccessor`, or your code sets it before the save.
- **Ids are time-ordered.** `Guid.CreateVersion7()` sorts by creation time, which keeps database indexes compact.
- **Events are never stored.** `DomainEvents` carries `[NotMapped]` on the aggregates.

---

<!-- nav -->
- Previous: [Raise and dispatch domain events](flows/domain-events.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
