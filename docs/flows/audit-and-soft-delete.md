# Audit and soft delete

_Step 3 of 6 in the [reading order](../README.md#reading-order)._

The core package defines the fields. `MasonLab.SharedKernel.EntityFrameworkCore` fills the times on save and guards
append-only rows; who made a change (`CreatedBy`, `UpdatedBy`, `DeletedBy`) is set by your code, which knows the user.

## Example

A complete console app with EF Core (SQLite in memory): the interceptor stamps the audit times, a soft delete stamps
`DeletedAt`, a query filter hides deleted rows, and a change to an append-only payment is refused. Packages:
`MasonLab.SharedKernel.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`,
`Microsoft.Extensions.DependencyInjection`.

```csharp
using MasonLab.SharedKernel.EntityFrameworkCore;
using MasonLab.SharedKernel.Entities.Interfaces;
using MasonLab.SharedKernel.Entities.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();

var services = new ServiceCollection()
    .AddAuditableSaveChangesInterceptor()                       // the interceptor, and TimeProvider.System if none is registered
    .AddDbContext<ShopDb>((provider, options) => options
        .UseSqlite(connection)
        .AddAuditableInterceptor(provider));         // audit times + the append-only guard
await using var app = services.BuildServiceProvider();

using (var scope = app.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    db.Database.EnsureCreated();
    db.Customers.Add(new Customer { Name = "Ayesha", CreatedBy = "admin" });
    db.Payments.Add(new Payment { Amount = 1500m });
    await db.SaveChangesAsync();
}

using (var scope = app.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    var customer = await db.Customers.SingleAsync();
    Console.WriteLine($"{customer.Name} created at {customer.CreatedAt:u}");

    customer.Name = "Ayesha Khan";
    await db.SaveChangesAsync();
    Console.WriteLine($"Updated at {customer.UpdatedAt:u}");

    customer.IsDeleted = true;                       // a soft delete: the row stays
    await db.SaveChangesAsync();
    Console.WriteLine($"Deleted at {customer.DeletedAt:u}");
    Console.WriteLine($"Visible: {await db.Customers.CountAsync()}, stored: {await db.Customers.IgnoreQueryFilters().CountAsync()}");

    (await db.Payments.SingleAsync()).Amount = 1;
    try
    {
        await db.SaveChangesAsync();
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine(ex.Message);
    }
}

public sealed class Customer : Entity
{
    public string Name { get; set; } = "";
}

// Payments are only ever inserted.
public sealed class Payment : IdEntity, IAppendOnly
{
    public decimal Amount { get; set; }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
}
```

```text
Ayesha created at 2026-12-23 14:34:04Z
Updated at 2026-12-23 14:34:04Z
Deleted at 2026-12-23 14:34:04Z
Visible: 0, stored: 1
Payment is append-only: refused 1 change(s). First: 01a2a352-d3d7-71b5-84cb-76632f5fa7e1 Modified (Amount).
```

Without dependency injection (a design-time factory, a migration tool, a test), pass the clock instead:
`options.AddAuditableInterceptor(TimeProvider.System)`. To stamp times without the guard, add
`new AuditableSaveChangesInterceptor(clock)` with `AddInterceptors`; to guard without stamping, call
`AddAppendOnlyInterceptor()`.

To add the filter to every soft-deletable entity at once, loop over the model in `OnModelCreating` and build the
`!e.IsDeleted` lambda for each type that implements `IBaseEntity`.

## On save

```mermaid
flowchart TD
    S([SaveChanges or SaveChangesAsync]) --> DC["Detect changes"]
    DC --> G{"Any IAppendOnly entry<br/>Modified or Deleted?"}
    G -->|yes| X(["log each row, throw InvalidOperationException:<br/>nothing is saved"])
    G -->|no| L{"For each IAuditableEntity entry"}
    L --> ST{"State"}
    ST -->|"Added, CreatedAt unset"| C["CreatedAt = now"]
    ST -->|Modified| U["UpdatedAt = now"]
    U --> D{"IsDeleted just turned true?"}
    D -->|yes| SD["DeletedAt = now"]
    D -->|no| N([saved])
    ST -->|"other"| N
    C --> N
    SD --> N
```

`now` is read once per save from the registered `TimeProvider`, so every row in one save gets the same time.

## What the interceptors do not do

- **Who.** `CreatedBy`, `UpdatedBy` and `DeletedBy` are yours to set: the interceptor cannot know the user.
- **Turn `Remove` into a soft delete.** `Remove` deletes the row. Soft delete by setting `IsDeleted = true`.
- **See set-based writes.** `ExecuteUpdate`, `ExecuteDelete` and raw SQL bypass the change tracker, so nothing is
  stamped or refused. That is how a deliberate purge of old append-only rows works.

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
