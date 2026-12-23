# MasonLab.SharedKernel documentation

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/shared-kernel#readme)
has the short pitch and quick reference.

`MasonLab.SharedKernel` ships types only: no interceptor, dispatcher or database code.
`MasonLab.SharedKernel.EntityFrameworkCore` adds the EF Core save interceptors that act on them. The flows below show
what the types promise and what the interceptors do on save.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. It walks the whole journey and links each
step to its flow page; every page ends with links to the previous and next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Start here: install to first end-to-end use, one step at a time, with links to each flow. |
| 2 | [Create an entity](flows/create-entity.md) | Ids, `WithId`, and what is set before the first save. |
| 3 | [Audit and soft delete](flows/audit-and-soft-delete.md) | How a save stamps the audit times, soft deletes and guards append-only rows. |
| 4 | [Raise and dispatch domain events](flows/domain-events.md) | From `RaiseDomainEvent` to handlers, inline or after commit. |
| 5 | [API reference](reference.md) | Every public type, setting and option in one place, and the behaviour you can rely on. |
| 6 | [Troubleshooting and FAQ](troubleshooting.md) | Fixes for the errors people hit first, and answers to common questions. |

## Terms

- **Aggregate:** an entity that is the entry point for changes to a cluster of objects, and raises domain events.
- **Domain event:** a record of something that happened (`OrderPlaced`), raised by an aggregate.
- **Inline event:** handled at once, before the save that raised it returns, rather than queued (`IInlineDomainEvent`).
- **Soft delete:** marking a row deleted (`IsDeleted`) instead of removing it.
- **Append-only:** an entity that is only inserted, never updated or deleted (`IAppendOnly`).
