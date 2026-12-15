<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/shared-kernel/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.SharedKernel

[![CI](https://github.com/masonlab-one/shared-kernel/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/shared-kernel/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.SharedKernel?label=NuGet)](https://www.nuget.org/packages/MasonLab.SharedKernel)
[![NuGet downloads](https://img.shields.io/nuget/dt/MasonLab.SharedKernel?label=downloads)](https://www.nuget.org/packages/MasonLab.SharedKernel)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/shared-kernel#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/shared-kernel/)

Base entity types and domain events for .NET domain models, shared by every MasonLab package that has entities, so an
app's own entities and a package's entities look the same to its interceptors, queries and event dispatch.

No dependencies, no framework, trim- and AOT-safe. Targets .NET 10 and 11.

```sh
dotnet add package MasonLab.SharedKernel
```

## What's in it

| Type | Gives |
| --- | --- |
| `IIdEntity`, `IdEntity` | A `Guid` id, time-ordered (version 7) by default |
| `IBaseEntity`, `BaseEntity` | Soft delete (`IsDeleted`) and `IsDefault` |
| `IAuditableEntity`, `AuditableEntity` | `CreatedBy`/`CreatedAt`, `UpdatedBy`/`UpdatedAt`, `DeletedBy`/`DeletedAt` |
| `IBaseIdEntity`, `IBaseAuditableEntity`, `IEntity` and their base classes | The combinations; `Entity` has all three |
| `AggregateEntity`, `IdAggregateEntity` | An aggregate root that collects domain events |
| `IDomainEvent`, `IInlineDomainEvent`, `IHasDomainEvents`, `HasDomainEventsBase` | Domain events and their collector |
| `IAppendOnly` | Marks an entity that is only ever inserted |
| `WithId(id)` | Sets an optional caller-chosen id; without one the generated id stays |

## Use

```csharp
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;

public sealed record OrderPlaced(Guid OrderId) : IDomainEvent;

public sealed class Order : AggregateEntity
{
    public void Place() => RaiseDomainEvent(new OrderPlaced(Id));
}
```

Audit fields have no required creator: domain code (yours or a package's) can create an entity without knowing the
user, and a save interceptor fills `CreatedBy` and the times for every `IAuditableEntity`. In EF Core, find them with
`ChangeTracker.Entries<IAuditableEntity>()`; drain events with `ChangeTracker.Entries<IHasDomainEvents>()` after
saving. `DomainEvents` carries `[NotMapped]`, so an ORM never stores it.

## Licence

Licensed under either of [Apache License, Version 2.0](https://github.com/masonlab-one/shared-kernel/blob/main/LICENSE-APACHE)
or [MIT license](https://github.com/masonlab-one/shared-kernel/blob/main/LICENSE-MIT) at your option. See [CONTRIBUTING](https://github.com/masonlab-one/shared-kernel/blob/main/CONTRIBUTING.md).
