# Troubleshooting and FAQ

_Step 6 of 6 in the [reading order](README.md#reading-order)._

Answers to the questions people ask first. Each links to the page with the full detail.

## Which base class should I use?

Most entities use `Entity` (id, soft delete, default flag, audit fields). An entity that raises events uses
`AggregateEntity`. Pick a smaller one only when a table really lacks those columns. The full list is in the
[API reference](reference.md#base-classes).

## `CreatedBy` is empty and `CreatedAt` is `0001-01-01`

The package only declares the fields; your save code fills them. Add a save interceptor (or override `SaveChanges`)
that sets them for every `IAuditableEntity`. A complete EF Core example is in
[Audit and soft delete](flows/audit-and-soft-delete.md#example-ef-core-interceptor-not-part-of-the-package).

## Deleted rows still show up in queries

Soft delete keeps the row with `IsDeleted = true`. Add a global query filter, such as
`modelBuilder.Entity<Order>().HasQueryFilter(o => !o.IsDeleted)`, so normal queries hide it.

## EF Core complains about `DomainEvents`

`AggregateEntity` and `IdAggregateEntity` mark it `[NotMapped]`. If you use `HasDomainEventsBase` on a mapped class,
ignore the property in your mapping: `builder.Ignore(e => e.DomainEvents)`.

## Events are published twice

Call `ClearDomainEvents()` after dispatching, so a second save does not publish them again. See
[Raise and dispatch domain events](flows/domain-events.md#rules).

## Can I choose the id myself?

Yes: `new Order().WithId(command.OrderId)`. With `null` it keeps the generated id. New ids are version 7 GUIDs, which
sort by creation time and keep indexes compact. See [Create an entity](flows/create-entity.md#ids).

## Does the package depend on EF Core?

No. It depends only on the .NET base library, so domain projects stay free of infrastructure. The EF Core code in these
pages is an example of what your infrastructure does with the types.

---

<!-- nav -->
- Previous: [API reference](reference.md)
- [Documentation home](README.md)
