using MasonLab.SharedKernel.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Refuses a save that would change or delete an <see cref="IAppendOnly"/> entity (an audit trail, a ledger line), by
/// throwing <see cref="InvalidOperationException"/>: changing one is a programming error. A soft delete is a change and
/// is refused the same way. Each refused entry is logged with its key and changed properties. Set-based
/// <c>ExecuteUpdate</c> and <c>ExecuteDelete</c> bypass saves, so a deliberate purge still works.
/// </summary>
public sealed partial class AppendOnlyInterceptor : SaveChangesInterceptor
{
    private AppendOnlyInterceptor()
    {
    }

    /// <summary>The one instance: the guard is stateless.</summary>
    public static AppendOnlyInterceptor Instance { get; } = new();

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Refuse(eventData);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Refuse(eventData);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Refuse(DbContextEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is not { } context)
        {
            return;
        }

        // Interceptors run before the save's own change detection, so an edit made through a navigation is still
        // Unchanged until changes are detected.
        context.ChangeTracker.DetectChanges();
        var touched = context.ChangeTracker.Entries()
            .Where(entry => entry.Entity is IAppendOnly && entry.State is EntityState.Modified or EntityState.Deleted)
            .ToList();
        if (touched.Count == 0)
        {
            return;
        }

        var logger = context.GetService<ILoggerFactory>()?.CreateLogger<AppendOnlyInterceptor>()
            ?? NullLogger<AppendOnlyInterceptor>.Instance;
        foreach (var entry in touched)
        {
            LogRefused(logger, entry.Metadata.DisplayName(), KeyOf(entry), entry.State, ChangedProperties(entry));
        }

        var first = touched[0];
        throw new InvalidOperationException(
            $"{first.Metadata.DisplayName()} is append-only: refused {touched.Count} change(s). " +
            $"First: {KeyOf(first)} {first.State} ({ChangedProperties(first)}).");
    }

    private static string KeyOf(EntityEntry entry) =>
        string.Join(",", entry.Properties.Where(property => property.Metadata.IsPrimaryKey()).Select(property => property.CurrentValue));

    private static string ChangedProperties(EntityEntry entry) =>
        entry.State == EntityState.Deleted
            ? "row deleted"
            : string.Join(",", entry.Properties.Where(property => property.IsModified).Select(property => property.Metadata.Name));

    [LoggerMessage(EventId = 1, Level = LogLevel.Error,
        Message = "Append-only entity {Entity} {Key} was {State}; changed properties: {Properties}")]
    private static partial void LogRefused(ILogger logger, string entity, string key, EntityState state, string properties);
}
