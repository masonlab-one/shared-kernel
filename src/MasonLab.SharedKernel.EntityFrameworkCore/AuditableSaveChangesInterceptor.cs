using MasonLab.SharedKernel.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Stamps the audit times of every <see cref="IAuditableEntity"/> on save, from one reading of the
/// <see cref="TimeProvider"/>, so no handler stamps time by hand:
/// <list type="bullet">
/// <item><b>Added</b>: sets <see cref="IAuditableEntity.CreatedAt"/> when it is unset, so a value given on purpose (seed
/// data, an import) is kept.</item>
/// <item><b>Modified</b>: sets <see cref="IAuditableEntity.UpdatedAt"/>; and when the entity is an
/// <see cref="IBaseEntity"/> whose <see cref="IBaseEntity.IsDeleted"/> just turned true, sets
/// <see cref="IAuditableEntity.DeletedAt"/> (a soft delete).</item>
/// </list>
/// Writes that bypass the change tracker (<c>ExecuteUpdate</c>, raw SQL) are not stamped. Thread-safe and stateless, so
/// one instance serves every context, pooled ones too.
/// </summary>
/// <param name="timeProvider">The clock.</param>
public sealed class AuditableSaveChangesInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        // Interceptors run before the save's own change detection: detect now, so an edit made through a navigation
        // property is Modified here too.
        context.ChangeTracker.DetectChanges();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added when entry.Entity.CreatedAt == default:
                    entry.Entity.CreatedAt = now;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    if (entry.Entity is IBaseEntity { IsDeleted: true }
                        && entry.Property(nameof(IBaseEntity.IsDeleted)).IsModified)
                    {
                        entry.Entity.DeletedAt = now;
                    }

                    break;
            }
        }
    }
}
