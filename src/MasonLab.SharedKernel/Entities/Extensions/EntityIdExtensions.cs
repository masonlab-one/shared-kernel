using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Extensions;

/// <summary>Helpers for entity ids.</summary>
public static class EntityIdExtensions
{
    /// <summary>
    /// Gives <paramref name="entity"/> the id <paramref name="id"/> when one is given; without one it keeps the
    /// time-ordered id it was created with. Handy in factory methods that take an optional id.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entity">The entity.</param>
    /// <param name="id">The id to use, or null to keep the current one.</param>
    /// <returns>The same entity, for chaining.</returns>
    public static T WithId<T>(this T entity, Guid? id)
        where T : IIdEntity
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (id is { } given)
        {
            entity.Id = given;
        }

        return entity;
    }
}
