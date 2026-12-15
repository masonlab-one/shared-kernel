# Getting started

_Step 1 of 6 in the [reading order](README.md#reading-order)._

Start here. This page takes one aggregate from install to saved, audited and with its events dispatched, and links each
step to the page that explains it in depth. Read it top to bottom once; then use the flow pages as reference.

## Requirements

- .NET 10 or .NET 11. No other packages.
- Your own save code (for example an EF Core interceptor) to fill the audit fields and dispatch events. The pages
  below show an example.

## The journey

```mermaid
flowchart LR
    S1["1. Install"] --> S2["2. Define entities"]
    S2 --> S3["3. Create one"]
    S3 --> S4["4. Raise events"]
    S4 --> S5["5. Save: audit and soft delete"]
    S5 --> S6["6. Dispatch events"]
```

## 1. Install

```bash
dotnet add package MasonLab.SharedKernel
```

## 2. Define your entities from the base classes

```csharp
public sealed record OrderPlaced(Guid OrderId) : IDomainEvent;

public sealed class Order : AggregateEntity
{
    public void Place() => RaiseDomainEvent(new OrderPlaced(Id));
}
```

Which base class to pick: [API reference](reference.md).

## 3. Create one

```csharp
var order = new Order().WithId(command.OrderId);   // keeps the generated version 7 id when OrderId is null
```

Details: [Create an entity](flows/create-entity.md).

## 4. Raise events in domain methods

```csharp
order.Place();   // OrderPlaced is collected on the aggregate, not yet published
```

## 5. Save: your interceptor fills audit fields and soft-deletes

The package ships the fields, not the persistence code. Add a save interceptor once per app. A complete EF Core
example: [Audit and soft delete](flows/audit-and-soft-delete.md).

## 6. Dispatch events around the save

Inline events (`IInlineDomainEvent`) run before the commit; the rest after it, then the aggregate is cleared. Details
and an example: [Raise and dispatch domain events](flows/domain-events.md).

## Where to go next

---

<!-- nav -->
- [Documentation home](README.md)
- Next: [Create an entity](flows/create-entity.md)
