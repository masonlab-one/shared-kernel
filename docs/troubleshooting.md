# Troubleshooting and FAQ

_Step 6 of 6 in the [reading order](README.md#reading-order)._

Answers to the questions people ask first. Each links to the page with the full detail.

## Which base class should I use?

Most entities use `Entity` (id, soft delete, default flag, audit fields). An entity that raises events uses
`AggregateEntity`. Pick a smaller one only when a table really lacks those columns. The full list is in the
[API reference](reference.md#base-classes).

## `CreatedBy` is empty and `CreatedAt` is `0001-01-01`

The core package only declares the fields. With EF Core, attach the interceptor
(`options.AddAuditableInterceptor(provider)` after `services.AddAuditableSaveChangesInterceptor()`): it fills `CreatedAt`,
`UpdatedAt` and `DeletedAt`. For `CreatedBy` and the other user fields, register an accessor that names the current user
(`services.AddAuditableSaveChangesInterceptor<SignedInUser>()`), or set them in your code. See
[Audit and soft delete](flows/audit-and-soft-delete.md#example).

## Deleted rows still show up in queries

Soft delete keeps the row with `IsDeleted = true`. Add a global query filter, such as
`modelBuilder.Entity<Order>().HasQueryFilter(o => !o.IsDeleted)`, so normal queries hide it.

## EF Core complains about `DomainEvents`

`AggregateEntity` and `IdAggregateEntity` mark it `[NotMapped]`. If you use `HasDomainEventsBase` on a mapped class,
ignore the property in your mapping: `builder.Ignore(e => e.DomainEvents)`.

## Events are published twice

The EF Core interceptor clears the aggregates before the save, so this happens only with your own dispatch code: call
`ClearDomainEvents()` once you have copied the events. See
[Raise and dispatch domain events](flows/domain-events.md#rules).

## My dispatcher is never called

The interceptor dispatches on `SaveChangesAsync` only; a synchronous `SaveChanges` leaves the events on the
aggregates. Check that the context options call `AddDomainEventInterceptor(provider)` and that
`AddDomainEventDispatch<TDispatcher>()` registered your dispatcher.

## `InvalidOperationException`: "is append-only: refused 1 change(s)"

A save tried to update or delete an `IAppendOnly` row (a ledger line, an audit record). Insert a correcting row
instead. To purge old rows on purpose, use `ExecuteDelete`, which bypasses the guard.

## Can I choose the id myself?

Yes: `new Order().WithId(command.OrderId)`. With `null` it keeps the generated id. New ids are version 7 GUIDs, which
sort by creation time and keep indexes compact. See [Create an entity](flows/create-entity.md#ids).

## Does the package depend on EF Core?

No. `MasonLab.SharedKernel` depends only on the .NET base library, so domain projects stay free of infrastructure.
The EF Core interceptors are in the separate `MasonLab.SharedKernel.EntityFrameworkCore`, which your persistence project
references.

---

<!-- nav -->
- Previous: [API reference](reference.md)
- [Documentation home](README.md)
