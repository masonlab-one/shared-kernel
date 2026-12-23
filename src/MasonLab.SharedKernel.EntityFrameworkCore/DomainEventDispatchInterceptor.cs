using System.Collections.Concurrent;
using MasonLab.SharedKernel.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Collects the domain events of every <see cref="IHasDomainEvents"/> entity in a save, clears them off the entities
/// before the save (so a save made by a handler can't dispatch them twice), and hands them to the
/// <see cref="IDomainEventDispatcher"/> after the commit. A failed save dispatches nothing.
/// </summary>
/// <remarks>
/// Only <c>SaveChangesAsync</c> dispatches: a synchronous <c>SaveChanges</c> leaves the events on the entities. The
/// dispatcher is resolved from a new service scope per save, so this singleton can sit on the singleton context
/// options and serve pooled contexts too.
/// </remarks>
/// <param name="scopeFactory">Creates the scope the dispatcher is resolved from.</param>
public sealed class DomainEventDispatchInterceptor(IServiceScopeFactory scopeFactory) : SaveChangesInterceptor
{
    // One instance serves every context at once: each save's events wait here, keyed by its context.
    private readonly ConcurrentDictionary<DbContext, List<IDomainEvent>> _pending = new();

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            var events = Drain(context);
            if (events.Count > 0)
            {
                _pending[context] = events;
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context && _pending.TryRemove(context, out var events))
        {
            var scope = scopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>()
                    .DispatchAsync(events, cancellationToken).ConfigureAwait(false);
            }
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        Forget(eventData);
        base.SaveChangesFailed(eventData);
    }

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(eventData);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    /// <inheritdoc />
    public override Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            _pending.TryRemove(context, out _);
        }

        return base.SaveChangesCanceledAsync(eventData, cancellationToken);
    }

    private void Forget(DbContextErrorEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            _pending.TryRemove(context, out _);
        }
    }

    private static List<IDomainEvent> Drain(DbContext context)
    {
        var entities = context.ChangeTracker.Entries<IHasDomainEvents>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();
        var events = entities.SelectMany(entity => entity.DomainEvents).ToList();
        foreach (var entity in entities)
        {
            entity.ClearDomainEvents();
        }

        return events;
    }
}
