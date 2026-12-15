namespace MasonLab.SharedKernel.Events;

/// <summary>A domain event handled inside the same save, before it commits, rather than after.</summary>
public interface IInlineDomainEvent : IDomainEvent;
