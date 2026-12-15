# Audit and soft delete

_Step 3 of 6 in the [reading order](../README.md#reading-order)._

The package defines the fields; your persistence layer fills them on save. This page shows the expected behaviour and
an example EF Core interceptor.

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

## Example: EF Core interceptor (not part of the package)

```csharp
public sealed class AuditInterceptor(ICurrentUser user, TimeProvider clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var entry in eventData.Context!.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedBy = user.Name;
                    entry.Entity.CreatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedBy = user.Name;
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }

        foreach (var entry in eventData.Context.ChangeTracker.Entries<IBaseEntity>()
                     .Where(e => e.State == EntityState.Deleted))
        {
            if (entry.Entity is IAppendOnly)
            {
                throw new InvalidOperationException($"{entry.Entity.GetType().Name} is append-only.");
            }

            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            if (entry.Entity is IAuditableEntity audited)
            {
                audited.DeletedBy = user.Name;
                audited.DeletedAt = now;
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
```

And the query filter, per entity or with a loop over the model:

```csharp
modelBuilder.Entity<Order>().HasQueryFilter(o => !o.IsDeleted);
```

---

<!-- nav -->
- Previous: [Create an entity](create-entity.md)
- [Documentation home](../README.md)
- Next: [Raise and dispatch domain events](domain-events.md)
