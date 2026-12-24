# Audit and soft delete

_Step 3 of 6 in the [reading order](../README.md#reading-order)._

The core package defines the fields. `MasonLab.SharedKernel.EntityFrameworkCore` fills the times on save and guards
append-only rows. It also fills who made a change (`CreatedBy`, `UpdatedBy`, `DeletedBy`) when you register an
`IAuditActorAccessor` that tells it the current user; without one, your code sets them.

## Example

A complete console app with EF Core (SQLite in memory): the interceptor stamps the audit times and the actor, a soft
delete stamps `DeletedAt` and `DeletedBy`, a query filter hides deleted rows, and a change to an append-only payment is
refused. Packages:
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
    .AddAuditableSaveChangesInterceptor<SignedInUser>()          // the interceptor, the actor, and TimeProvider.System
    .AddDbContext<ShopDb>((provider, options) => options
        .UseSqlite(connection)
        .AddAuditableInterceptor(provider));         // audit times + the append-only guard
await using var app = services.BuildServiceProvider();

using (var scope = app.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    db.Database.EnsureCreated();
    SignedInUser.Name = "admin";
    db.Customers.Add(new Customer { Name = "Ayesha" });
    db.Payments.Add(new Payment { Amount = 1500m });
    await db.SaveChangesAsync();
}

using (var scope = app.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    var customer = await db.Customers.SingleAsync();
    Console.WriteLine($"{customer.Name} created by {customer.CreatedBy} at {customer.CreatedAt:u}");

    SignedInUser.Name = "support";
    customer.Name = "Ayesha Khan";
    await db.SaveChangesAsync();
    Console.WriteLine($"Updated by {customer.UpdatedBy} at {customer.UpdatedAt:u}");

    customer.IsDeleted = true;                       // a soft delete: the row stays
    await db.SaveChangesAsync();
    Console.WriteLine($"Deleted by {customer.DeletedBy} at {customer.DeletedAt:u}");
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

// The interceptor is a singleton, so the accessor reads ambient state. A web app reads the signed-in user from
// IHttpContextAccessor instead; a background job sets a system name.
public sealed class SignedInUser : IAuditActorAccessor
{
    private static readonly AsyncLocal<string?> Current = new();

    public static string? Name { get => Current.Value; set => Current.Value = value; }

    public string? CurrentActor => Name;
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
Ayesha created by admin at 2026-12-24 23:19:00Z
Updated by support at 2026-12-24 23:19:00Z
Deleted by support at 2026-12-24 23:19:00Z
Visible: 0, stored: 1
Payment is append-only: refused 1 change(s). First: 01a2aa59-c814-7e2a-bcf1-8bc7233b4336 Modified (Amount).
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
    ST -->|Added| C["CreatedAt = now, if unset<br/>CreatedBy = actor, if empty"]
    ST -->|Modified| U["UpdatedAt = now<br/>UpdatedBy = actor, unless set in this save"]
    U --> D{"IsDeleted just turned true?"}
    D -->|yes| SD["DeletedAt = now<br/>DeletedBy = actor, unless set in this save"]
    D -->|no| N([saved])
    ST -->|"other"| N
    C --> N
    SD --> N
```

`now` is read once per save from the registered `TimeProvider`, so every row in one save gets the same time. `actor`
is read once per save from the registered `IAuditActorAccessor`; with no accessor, or when it returns null or empty, the
`*By` members are left as your code set them.

## Who made the change

The interceptor is a singleton (pooled contexts hold it), so the accessor is a singleton too and reads ambient state.
In ASP.NET Core, read the signed-in user:

```csharp
public sealed class SignedInUser(IHttpContextAccessor http) : IAuditActorAccessor
{
    public string? CurrentActor => http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddAuditableSaveChangesInterceptor<SignedInUser>();
```

A background job has no request: return a system name such as `"system"` there, for example from an `AsyncLocal` the
job sets, as in the example above. Without a service provider (a design-time factory, a test), pass the accessor
yourself:
`options.AddInterceptors(new AuditableSaveChangesInterceptor(TimeProvider.System, accessor))`.

## What the interceptors do not do

- **Know the user by itself.** `CreatedBy`, `UpdatedBy` and `DeletedBy` are filled only through an
  `IAuditActorAccessor` you register.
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
