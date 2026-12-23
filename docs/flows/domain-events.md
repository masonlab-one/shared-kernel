# Raise and dispatch domain events

_Step 4 of 6 in the [reading order](../README.md#reading-order)._

Aggregates collect events while domain code runs. `MasonLab.SharedKernel.EntityFrameworkCore` takes them off the
aggregates when the save starts and, once the rows are written, hands them to your `IDomainEventDispatcher`. The
dispatcher is yours: an in-process mediator, a message bus with an outbox, or plain handlers.

## Example

A complete console app with EF Core: an inline event is handled at once, and an ordinary event is queued once the
order is saved. Packages: `MasonLab.SharedKernel.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`,
`Microsoft.Extensions.DependencyInjection`.

```csharp
using MasonLab.SharedKernel.EntityFrameworkCore;
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();

var services = new ServiceCollection()
    .AddDomainEventDispatch<ConsoleDispatcher>()     // the interceptor, and your dispatcher as a scoped service
    .AddDbContext<ShopDb>((provider, options) => options
        .UseSqlite(connection)
        .AddDomainEventInterceptor(provider));
await using var app = services.BuildServiceProvider();

using var scope = app.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
db.Database.EnsureCreated();

var order = new Order { Total = 2500m };
order.Place();                                       // raises OrderPlaced and PermissionsChanged
db.Orders.Add(order);
await db.SaveChangesAsync();                         // commits, then hands both events to ConsoleDispatcher

Console.WriteLine($"Events left on the order: {order.DomainEvents.Count}");

public sealed record OrderPlaced(Guid OrderId) : IDomainEvent;               // can wait: queue it

public sealed record PermissionsChanged(Guid OrderId) : IInlineDomainEvent;  // must take effect now

public sealed class Order : AggregateEntity
{
    public decimal Total { get; set; }

    public void Place()
    {
        RaiseDomainEvent(new OrderPlaced(Id));
        RaiseDomainEvent(new PermissionsChanged(Id));
    }
}

// Yours: an in-process mediator, a message bus with an outbox, or plain handlers.
public sealed class ConsoleDispatcher(ShopDb db) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            switch (domainEvent)
            {
                case IInlineDomainEvent:
                    Console.WriteLine($"Handled now: {domainEvent.GetType().Name}");
                    break;
                case OrderPlaced placed:
                    var saved = await db.Orders.AnyAsync(o => o.Id == placed.OrderId, cancellationToken);
                    Console.WriteLine($"Queued: {nameof(OrderPlaced)} (order saved: {saved})");
                    break;
            }
        }
    }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
```

```text
Queued: OrderPlaced (order saved: True)
Handled now: PermissionsChanged
Events left on the order: 0
```

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant H as Command handler
    participant A as Aggregate
    participant DB as SaveChangesAsync
    participant I as DomainEventDispatchInterceptor
    participant D as Your IDomainEventDispatcher

    H->>A: order.Place()
    A->>A: RaiseDomainEvent(new OrderPlaced(Id))
    H->>DB: SaveChangesAsync
    DB->>I: SavingChangesAsync
    I->>A: copy events, then ClearDomainEvents()
    DB->>DB: write rows, commit
    alt save failed
        DB->>I: SaveChangesFailed: events dropped
    else saved
        DB->>I: SavedChangesAsync
        I->>D: DispatchAsync(events) in a new service scope
    end
    DB-->>H: rows saved
```

## Choosing inline or queued

Both kinds reach the dispatcher after the rows are written, before `SaveChangesAsync` returns. The marker tells your
dispatcher how to deliver them:

| Event type | Deliver | Use for | If the handler fails |
| --- | --- | --- | --- |
| `IInlineDomainEvent` | At once, awaited | Reactions that must take effect now: sign the user out, drop a permission cache. | `SaveChangesAsync` throws, though the rows are saved. |
| `IDomainEvent` | Queued: outbox, message bus, background work | Email, messages to other services, slow work. | Retried by your queue; the save is unaffected. |

Inside your own transaction (`BeginTransactionAsync`), the dispatcher runs before your commit, so an inline handler
that writes through the same connection is part of that transaction.

## Rules

- **Events describe the past.** Name them in the past tense (`OrderPlaced`), usually as immutable records.
- **Raise in domain methods.** The aggregate raises events when its state changes, not the handler.
- **Cleared before the save.** The interceptor clears the aggregates first, so a save made by a handler cannot
  dispatch the same events again.
- **Async saves only.** `SaveChanges` (synchronous) dispatches nothing and leaves the events on the aggregates.
- **One dispatcher scope per save.** The dispatcher and anything it injects (a `DbContext` too) come from a new scope.
- **Not stored.** `DomainEvents` is `[NotMapped]` on `AggregateEntity` and `IdAggregateEntity`. If you use
  `HasDomainEventsBase` on a mapped class, ignore the property in your mapping.

---

<!-- nav -->
- Previous: [Audit and soft delete](audit-and-soft-delete.md)
- [Documentation home](../README.md)
- Next: [API reference](../reference.md)
