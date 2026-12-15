# MasonLab.SharedKernel documentation

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/shared-kernel#readme)
has the short pitch and quick reference.

The package ships types only: no interceptor, dispatcher or database code. The flows below show what the types promise
and where your infrastructure (for example EF Core interceptors) takes over. Code in these pages outside the package is
marked as an example.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. It walks the whole journey and links each
step to its flow page; every page ends with links to the previous and next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Start here: install to first end-to-end use, one step at a time, with links to each flow. |
| 2 | [Architecture](architecture.md) | The interfaces and base classes, and how they combine. |
| 3 | [Create an entity](flows/create-entity.md) | Ids, `WithId`, and what is set before the first save. |
| 4 | [Audit and soft delete](flows/audit-and-soft-delete.md) | How a save fills the audit fields and turns deletes into soft deletes. |
| 5 | [Raise and dispatch domain events](flows/domain-events.md) | From `RaiseDomainEvent` to handlers, inline or after commit. |
| 6 | [Release a version](flows/release.md) | How a tag on `main` becomes a package on nuget.org. |

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/shared-kernel#readme)
has the short pitch and quick reference.

- **Aggregate:** an entity that is the entry point for changes to a cluster of objects, and raises domain events.
- **Domain event:** a record of something that happened (`OrderPlaced`), raised by an aggregate.
- **Inline event:** handled inside the same save, before it commits (`IInlineDomainEvent`).
- **Soft delete:** marking a row deleted (`IsDeleted`) instead of removing it.
- **Append-only:** an entity that is only inserted, never updated or deleted (`IAppendOnly`).
