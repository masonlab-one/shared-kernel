# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.1.0] - 2026-12-15

### Added
- Entity interfaces `IIdEntity`, `IBaseEntity`, `IAuditableEntity`, `IBaseIdEntity`, `IBaseAuditableEntity`, `IEntity`,
  `IAppendOnly`, and base classes `IdEntity`, `BaseEntity`, `AuditableEntity`, `BaseIdEntity`, `BaseAuditableEntity`,
  `Entity`. Ids are version 7 GUIDs.
- Aggregates `AggregateEntity` and `IdAggregateEntity`, and domain events `IDomainEvent`, `IInlineDomainEvent`,
  `IHasDomainEvents`, `HasDomainEventsBase`.
- `WithId(id)` extension: sets an optional caller-chosen id, else keeps the generated one.
- Targets net10.0 and net11.0; no dependencies; trim- and AOT-safe.
