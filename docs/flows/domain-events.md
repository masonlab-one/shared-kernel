# Raise and dispatch domain events

_Step 4 of 6 in the [reading order](../README.md#reading-order)._

Aggregates collect events while domain code runs. Your persistence layer dispatches them around the save: inline
events before the commit, the rest after it.

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant H as Command handler
    participant A as Aggregate (AggregateEntity)
    participant DB as DbContext.SaveChanges
    participant I as Dispatch interceptor (yours)
    participant IH as Inline handlers
    participant AH as After-commit handlers

    H->>A: order.Place()
    A->>A: RaiseDomainEvent(new OrderPlaced(Id))
    Note right of A: null throws ArgumentNullException
    H->>DB: SaveChangesAsync
    DB->>I: SavingChanges
    I->>I: collect events from Entries<IHasDomainEvents>()
    loop each IInlineDomainEvent
        I->>IH: handle (same transaction)
        Note right of IH: may change more entities,<br/>saved in this same commit
    end
    DB->>DB: commit
    DB->>I: SavedChanges
    loop each other IDomainEvent
        I->>AH: publish (outbox, message bus or in-process)
    end
    I->>A: ClearDomainEvents()
```

## Choosing inline or after commit

| Event type | Runs | Use for | If the handler fails |
| --- | --- | --- | --- |
| `IInlineDomainEvent` | Before commit, inside the save | Keeping other data in the same transaction consistent (update a balance, write a ledger line). | The save fails; nothing is committed. |
| `IDomainEvent` | After commit | Side effects outside the database: email, messages to other services, cache invalidation. | The data is already saved; retry or use an outbox. |

## Rules

- **Events describe the past.** Name them in the past tense (`OrderPlaced`), usually as immutable records.
- **Raise in domain methods.** The aggregate raises events when its state changes, not the handler.
- **Clear after dispatch.** `ClearDomainEvents()` empties the list so a second save does not publish them again.
- **Not stored.** `DomainEvents` is `[NotMapped]` on `AggregateEntity` and `IdAggregateEntity`. If you use
  `HasDomainEventsBase` on a mapped class, ignore the property in your mapping.
- **Snapshot before handling.** Copy the events to a list before calling handlers, since inline handlers may raise more
  events on other aggregates.

---

<!-- nav -->
- Previous: [Audit and soft delete](audit-and-soft-delete.md)
- [Documentation home](../README.md)
- Next: [API reference](../reference.md)
