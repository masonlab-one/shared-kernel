using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>Attaches the shared kernel's interceptors to a <see cref="DbContextOptionsBuilder"/>.</summary>
public static class SharedKernelDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Attaches the <see cref="AuditableSaveChangesInterceptor"/> registered with
    /// <see cref="SharedKernelServiceCollectionExtensions.AddAuditableSaveChangesInterceptor"/>, and the
    /// <see cref="AppendOnlyInterceptor"/>. For the <c>(serviceProvider, options)</c> overloads of <c>AddDbContext</c>,
    /// <c>AddDbContextPool</c> and <c>AddDbContextFactory</c>.
    /// </summary>
    /// <param name="optionsBuilder">The context options.</param>
    /// <param name="serviceProvider">The application's services.</param>
    /// <returns>The same builder.</returns>
    public static DbContextOptionsBuilder AddAuditableInterceptor(
        this DbContextOptionsBuilder optionsBuilder, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        optionsBuilder.AddInterceptors(serviceProvider.GetRequiredService<AuditableSaveChangesInterceptor>());
        return optionsBuilder.AddAppendOnlyInterceptor();
    }

    /// <summary>
    /// Attaches a new <see cref="AuditableSaveChangesInterceptor"/> over <paramref name="timeProvider"/>, and the
    /// <see cref="AppendOnlyInterceptor"/>. For contexts built without a service provider (a design-time factory, a
    /// migration tool, a test).
    /// </summary>
    /// <param name="optionsBuilder">The context options.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The same builder.</returns>
    public static DbContextOptionsBuilder AddAuditableInterceptor(
        this DbContextOptionsBuilder optionsBuilder, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(timeProvider);
        optionsBuilder.AddInterceptors(new AuditableSaveChangesInterceptor(timeProvider));
        return optionsBuilder.AddAppendOnlyInterceptor();
    }

    /// <summary>Attaches only the <see cref="AppendOnlyInterceptor"/>, for a context that stamps no audit times.</summary>
    /// <param name="optionsBuilder">The context options.</param>
    /// <returns>The same builder.</returns>
    public static DbContextOptionsBuilder AddAppendOnlyInterceptor(this DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        return optionsBuilder.AddInterceptors(AppendOnlyInterceptor.Instance);
    }

    /// <summary>
    /// Attaches the <see cref="DomainEventDispatchInterceptor"/> registered with
    /// <see cref="SharedKernelServiceCollectionExtensions.AddDomainEventDispatch{TDispatcher}"/>.
    /// </summary>
    /// <param name="optionsBuilder">The context options.</param>
    /// <param name="serviceProvider">The application's services.</param>
    /// <returns>The same builder.</returns>
    public static DbContextOptionsBuilder AddDomainEventInterceptor(
        this DbContextOptionsBuilder optionsBuilder, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        return optionsBuilder.AddInterceptors(serviceProvider.GetRequiredService<DomainEventDispatchInterceptor>());
    }
}
