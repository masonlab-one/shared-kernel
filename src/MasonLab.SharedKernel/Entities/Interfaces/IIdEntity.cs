namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>An entity identified by a <see cref="Guid"/>.</summary>
public interface IIdEntity
{
    /// <summary>The entity's id; a time-ordered (version 7) <see cref="Guid"/> unless set otherwise.</summary>
    Guid Id { get; set; }
}
