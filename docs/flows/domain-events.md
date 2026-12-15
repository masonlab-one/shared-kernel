# Raise and dispatch domain events

_Step 4 of 6 in the [reading order](../README.md#reading-order)._

Aggregates collect events while domain code runs. Your persistence layer dispatches them around the save: inline
events before the commit, the rest after it.

## Example

A complete console app with EF Core: an inline event updates a balance in the same transaction, and an after-commit
event sends an email only once the order is saved. The dispatcher lives in your app, not in the package. Packages:
`MasonLab.SharedKernel`, `Microsoft.EntityFrameworkCore.Sqlite`.

```csharp
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var options = new DbContextOptionsBuilder<ShopDb>().UseSqlite(connection).Options;

using var db = new ShopDb(options, new ConsoleDispatcher());
db.Database.EnsureCreated();

var customer = new Customer();
db.Customers.Add(customer);
await db.SaveChangesAsync();

var order = new Order { CustomerId = customer.Id, Total = 2500m };
db.Orders.Add(order);
order.Place();                       // raises OrderPlaced (after commit) and OrderCharged (inline)
await db.SaveChangesAsync();         // handles OrderCharged, commits, then handles OrderPlaced

Console.WriteLine($"Balance: {customer.Balance}, events left: {order.DomainEvents.Count}");

public sealed record OrderPlaced(Guid OrderId) : IDomainEvent;               // after commit: email, messages

public sealed record OrderCharged(Guid CustomerId, decimal Amount) : IInlineDomainEvent; // same transaction

public sealed class Customer : AggregateEntity
{
    public decimal Balance { get; set; }
}

public sealed class Order : AggregateEntity
{
    public Guid CustomerId { get; set; }

    public decimal Total { get; set; }

    public void Place()
    {
        RaiseDomainEvent(new OrderCharged(CustomerId, Total));
        RaiseDomainEvent(new OrderPlaced(Id));
    }
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IDomainEvent domainEvent, ShopDb db, CancellationToken cancellationToken);
}

public sealed class ConsoleDispatcher : IDomainEventDispatcher
{
    public async Task DispatchAsync(IDomainEvent domainEvent, ShopDb db, CancellationToken cancellationToken)
    {
        switch (domainEvent)
        {
            case OrderCharged charged:
                var customer = await db.Customers.FindAsync([charged.CustomerId], cancellationToken);
                customer!.Balance -= charged.Amount;
                Console.WriteLine($"Inline: charged {charged.Amount}");
                break;
            case OrderPlaced placed:
                Console.WriteLine($"After commit: email for order {placed.OrderId}");
                break;
        }
    }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options, IDomainEventDispatcher dispatcher) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Order> Orders => Set<Order>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);

        // Inline events, before the commit. Handlers may raise more, so loop until none are left.
        List<IDomainEvent> inline;
        while ((inline = TakeEvents(e => e is IInlineDomainEvent)).Count > 0)
        {
            foreach (var domainEvent in inline)
            {
                await dispatcher.DispatchAsync(domainEvent, this, cancellationToken);
            }
        }

        var afterCommit = TakeEvents(_ => true); // snapshot before saving
        var rows = await base.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        foreach (var domainEvent in afterCommit)
        {
            await dispatcher.DispatchAsync(domainEvent, this, cancellationToken);
        }

        return rows;
    }

    // Copies the matching events off every tracked aggregate and clears them there.
    private List<IDomainEvent> TakeEvents(Func<IDomainEvent, bool> match)
    {
        var taken = new List<IDomainEvent>();
        foreach (var entry in ChangeTracker.Entries<IHasDomainEvents>())
        {
            var all = entry.Entity.DomainEvents.ToList();
            var (picked, rest) = (all.Where(match).ToList(), all.Where(e => !match(e)).ToList());
            if (picked.Count == 0)
            {
                continue;
            }

            taken.AddRange(picked);
            entry.Entity.ClearDomainEvents();
            rest.ForEach(entry.Entity.RaiseDomainEvent);
        }

        return taken;
    }
}
```

```text
Inline: charged 2500
After commit: email for order 01a27bfc-ad91-721b-a9fd-868eee0cc2a5
Balance: -2500, events left: 0
```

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
