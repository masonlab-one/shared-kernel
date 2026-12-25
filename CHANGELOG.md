# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.3.0] - 2026-12-25

### Added
- `IAuditActorAccessor`: register one (`AddAuditableSaveChangesInterceptor<TAccessor>()`, or pass it to the new
  `AuditableSaveChangesInterceptor(TimeProvider, IAuditActorAccessor?)` constructor) and the audit interceptor fills
  `CreatedBy` when empty, `UpdatedBy` on change and `DeletedBy` on a soft delete, keeping values the save sets on
  purpose. Without one, nothing changes.

## [0.2.0] - 2026-12-23

### Added
- New package `MasonLab.SharedKernel.EntityFrameworkCore` (EF Core 10 on net10.0, EF Core 11 on net11.0):
  - `AuditableSaveChangesInterceptor`: stamps `CreatedAt` when unset, `UpdatedAt` on change, and `DeletedAt` when
    `IsDeleted` turns true, from one reading of `TimeProvider`.
  - `AppendOnlyInterceptor`: refuses a save that updates or deletes an `IAppendOnly` entity, logs each refused row and
    throws `InvalidOperationException`. `ExecuteUpdate`/`ExecuteDelete` still work, for deliberate purges.
  - `DomainEventDispatchInterceptor` and `IDomainEventDispatcher`: takes the events off the aggregates before the save
    and hands them to your dispatcher after it; a failed save dispatches nothing. `SaveChangesAsync` only.
  - `AddAuditableSaveChangesInterceptor`, `AddDomainEventDispatch<TDispatcher>` and the `DbContextOptionsBuilder` extensions
    `AddAuditableInterceptor`, `AddAppendOnlyInterceptor`, `AddDomainEventInterceptor`.

### Changed
- `IInlineDomainEvent` documentation: an inline event is handled at once, before the save that raised it returns,
  rather than queued for later delivery. Nothing in the type changed.

## [0.1.0] - 2026-12-15

### Added
- Entity interfaces `IIdEntity`, `IBaseEntity`, `IAuditableEntity`, `IBaseIdEntity`, `IBaseAuditableEntity`, `IEntity`,
  `IAppendOnly`, and base classes `IdEntity`, `BaseEntity`, `AuditableEntity`, `BaseIdEntity`, `BaseAuditableEntity`,
  `Entity`. Ids are version 7 GUIDs.
- Aggregates `AggregateEntity` and `IdAggregateEntity`, and domain events `IDomainEvent`, `IInlineDomainEvent`,
  `IHasDomainEvents`, `HasDomainEventsBase`.
- `WithId(id)` extension: sets an optional caller-chosen id, else keeps the generated one.
- Targets net10.0 and net11.0; no dependencies; trim- and AOT-safe.
