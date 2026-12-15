# Audit and soft delete

_Step 3 of 6 in the [reading order](../README.md#reading-order)._

The package defines the fields; your persistence layer fills them on save. This page shows the expected behaviour and
a complete EF Core example.

## Example

A complete console app with EF Core (SQLite in memory): the interceptor fills the audit fields, turns deletes into soft
deletes, refuses deletes of append-only rows, and a query filter hides deleted rows. Packages:
`MasonLab.SharedKernel`, `Microsoft.EntityFrameworkCore.Sqlite`.

```csharp
using MasonLab.SharedKernel.Entities.Interfaces;
using MasonLab.SharedKernel.Entities.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();

var options = new DbContextOptionsBuilder<ShopDb>()
    .UseSqlite(connection)
    .AddInterceptors(new AuditInterceptor(new FixedUser("alice"), TimeProvider.System))
    .Options;

using (var db = new ShopDb(options))
{
    db.Database.EnsureCreated();
    db.Customers.Add(new Customer { Name = "Ayesha" });
    db.Payments.Add(new Payment { Amount = 1500m });
    await db.SaveChangesAsync();
}

using (var db = new ShopDb(options))
{
    var customer = await db.Customers.SingleAsync();
    Console.WriteLine($"{customer.Name} created by {customer.CreatedBy} at {customer.CreatedAt:u}");

    customer.Name = "Ayesha Khan";
    await db.SaveChangesAsync();
    Console.WriteLine($"Updated by {customer.UpdatedBy}");

    db.Customers.Remove(customer);                 // becomes an UPDATE: IsDeleted = 1
    await db.SaveChangesAsync();
    Console.WriteLine($"Visible: {await db.Customers.CountAsync()}, stored: {await db.Customers.IgnoreQueryFilters().CountAsync()}");

    db.Payments.Remove(await db.Payments.SingleAsync());
    try
    {
        await db.SaveChangesAsync();
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine(ex.Message);
    }
}

public interface ICurrentUser
{
    string Name { get; }
}

public sealed record FixedUser(string Name) : ICurrentUser;

public sealed class Customer : Entity
{
    public string Name { get; set; } = "";
}

// Payments are never deleted, not even softly.
public sealed class Payment : Entity, IAppendOnly
{
    public decimal Amount { get; set; }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
        modelBuilder.Entity<Payment>().HasQueryFilter(p => !p.IsDeleted);
    }
}

public sealed class AuditInterceptor(ICurrentUser user, TimeProvider clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context!);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context!);
        return base.SavingChanges(eventData, result);
    }

    private void Apply(DbContext context)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries<IBaseEntity>().Where(e => e.State == EntityState.Deleted))
        {
            if (entry.Entity is IAppendOnly)
            {
                throw new InvalidOperationException($"{entry.Entity.GetType().Name} is append-only.");
            }

            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            if (entry.Entity is IAuditableEntity deleted)
            {
                deleted.DeletedBy = user.Name;
                deleted.DeletedAt = now;
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedBy = user.Name;
                    entry.Entity.CreatedAt = now;
                    break;
                case EntityState.Modified when !entry.Entity.DeletedAt.HasValue:
                    entry.Entity.UpdatedBy = user.Name;
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }
}
```

```text
Ayesha created by alice at 2026-12-15 23:14:45Z
Updated by alice
Visible: 0, stored: 1
Payment is append-only.
```

To add the filter to every soft-deletable entity at once, loop over the model in `OnModelCreating` and build the
`!e.IsDeleted` lambda for each type that implements `IBaseEntity`.

## On save

```mermaid
flowchart TD
    S([SaveChanges]) --> L{"For each tracked entry"}
    L --> A{"IAuditableEntity?"}
    A -->|no| D
    A -->|yes| ST{"State"}
    ST -->|Added| C["CreatedBy = current user<br/>CreatedAt = UtcNow"]
    ST -->|Modified| U["UpdatedBy = current user<br/>UpdatedAt = UtcNow"]
    ST -->|Deleted| D
    D{"IBaseEntity and Deleted?"}
    D -->|yes| AO{"IAppendOnly?"}
    AO -->|yes| X(["refuse: append-only rows are never deleted"])
    AO -->|no| SD["State = Modified<br/>IsDeleted = true<br/>DeletedBy, DeletedAt (if auditable)"]
    D -->|no| N([unchanged])
    C --> N
    U --> N
    SD --> N
```

## Rules the types imply

- **Times are UTC.** All audit times are `DateTime` values meant to hold UTC.
- **Creator is required by the time it is stored.** `CreatedBy` is non-null but may be empty until the first save.
  Use a system name (such as `"system"`) for background jobs.
- **Soft-deleted rows stay.** `IsDeleted = true` keeps the row; add a global query filter so normal queries hide it.
- **Defaults are protected.** `IsDefault = true` marks a row the app seeds (a default role, a default plan). Your code
  decides how to protect it, typically by refusing to delete or rename it.
- **Append-only rows have no change audit.** `IAppendOnly` entities (ledger lines, audit records) are inserted only, so
  updates and deletes should be refused.

---

<!-- nav -->
- Previous: [Create an entity](create-entity.md)
- [Documentation home](../README.md)
- Next: [Raise and dispatch domain events](domain-events.md)
