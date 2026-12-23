namespace MasonLab.SharedKernel.Events;

/// <summary>
/// A domain event to handle at once, before the save that raised it returns, rather than queue for later delivery: a
/// reaction that must take effect immediately (sign the user out, drop a permission cache).
/// </summary>
public interface IInlineDomainEvent : IDomainEvent;
