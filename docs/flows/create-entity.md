# Create an entity

_Step 2 of 6 in the [reading order](../README.md#reading-order)._

What an entity holds from `new` until its first save.

## Example

An entity from `new` to just before its first save. Nothing here touches a database.

```csharp
using MasonLab.SharedKernel.Entities.Extensions;
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;

// A request may carry an id chosen by the client (for idempotent retries), or none.
var request = new PlaceOrder(CustomerId: Guid.NewGuid(), OrderId: null);

var order = new Order(request.CustomerId).WithId(request.OrderId); // null: keeps the generated version 7 id
Console.WriteLine(order.Id);                        // a version 7 GUID, sorts by creation time
Console.WriteLine(order.Id.Version);                // 7
Console.WriteLine(order.CreatedBy.Length);          // 0: filled by your save interceptor
Console.WriteLine(order.CreatedAt == default);      // True: filled on save, in UTC
Console.WriteLine(order.DomainEvents.Count);        // 0

order.Place();
Console.WriteLine(order.DomainEvents.Count);        // 1: OrderPlaced, waiting for dispatch

var retried = new Order(request.CustomerId).WithId(Guid.Parse("0198f3a2-5c1e-7b4a-9d2f-3e6a8b1c4d5e"));
Console.WriteLine(retried.Id);                      // the id the client sent

public sealed record PlaceOrder(Guid CustomerId, Guid? OrderId);

public sealed record OrderPlaced(Guid OrderId, Guid CustomerId) : IDomainEvent;

// AggregateEntity: Guid Id, audit fields, soft delete and domain events.
public sealed class Order(Guid customerId) : AggregateEntity
{
    public Guid CustomerId { get; private set; } = customerId;

    public bool IsPlaced { get; private set; }

    public void Place()
    {
        if (IsPlaced)
        {
            return;
        }

        IsPlaced = true;
        RaiseDomainEvent(new OrderPlaced(Id, CustomerId));
    }
}
```

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant Code as Domain or application code
    participant E as Entity (e.g. Order : AggregateEntity)
    participant Ext as WithId

    Code->>E: new Order()
    E->>E: Id = Guid.CreateVersion7()
    E->>E: IsDeleted = false, IsDefault = false
    E->>E: CreatedBy = "", CreatedAt = default
    E->>E: Updated*, Deleted* = null
    opt caller supplies an id (import, idempotent create, tests)
        Code->>Ext: order.WithId(request.Id)
        alt id has a value
            Ext->>E: Id = id
        else null
            Ext-->>Code: generated id stays
        end
    end
    Code->>E: domain methods (may raise events)
```

## Ids

- Every `IIdEntity` base class sets `Id = Guid.CreateVersion7()` on construction. Version 7 GUIDs start with a
  timestamp, so new rows sort after old ones and B-tree indexes stay compact.
- `WithId(Guid? id)` sets a caller-chosen id only when one is given, and returns the entity so it chains:
  `new Order().WithId(command.OrderId)`. With `null` it does nothing, so optional ids in requests need no `if`.
- `Id` has a public setter so ORMs can materialise rows. Domain code should not reassign it after the first save.

## What is still empty

| Field | Value before save | Filled by |
| --- | --- | --- |
| `CreatedBy` | `""` | Your save interceptor ([Audit and soft delete](audit-and-soft-delete.md)). |
| `CreatedAt` | `default(DateTime)` | Your save interceptor, in UTC. |
| `UpdatedBy`, `UpdatedAt` | `null` | Your save interceptor, on later saves. |
| `DeletedBy`, `DeletedAt` | `null` | Your save interceptor, on a soft delete. |
| `DomainEvents` | empty | `RaiseDomainEvent` in domain methods. |

---

<!-- nav -->
- Previous: [Getting started](../getting-started.md)
- [Documentation home](../README.md)
- Next: [Audit and soft delete](audit-and-soft-delete.md)
