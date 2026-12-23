using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>Registers the shared kernel's interceptors as singletons, so the singleton context options can hold them.</summary>
public static class SharedKernelServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <see cref="AuditableSaveChangesInterceptor"/>, and <see cref="TimeProvider.System"/> when no
    /// <see cref="TimeProvider"/> is registered. Attach it with
    /// <see cref="SharedKernelDbContextOptionsBuilderExtensions.AddAuditableInterceptor(Microsoft.EntityFrameworkCore.DbContextOptionsBuilder, IServiceProvider)"/>.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddAuditableSaveChangesInterceptor(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<AuditableSaveChangesInterceptor>();
        return services;
    }

    /// <summary>
    /// Registers the <see cref="DomainEventDispatchInterceptor"/> and <typeparamref name="TDispatcher"/> as the scoped
    /// <see cref="IDomainEventDispatcher"/>. Attach it with
    /// <see cref="SharedKernelDbContextOptionsBuilderExtensions.AddDomainEventInterceptor"/>.
    /// </summary>
    /// <typeparam name="TDispatcher">Your dispatcher.</typeparam>
    /// <param name="services">The application's services.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddDomainEventDispatch<TDispatcher>(this IServiceCollection services)
        where TDispatcher : class, IDomainEventDispatcher
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<DomainEventDispatchInterceptor>();
        services.TryAddScoped<IDomainEventDispatcher, TDispatcher>();
        return services;
    }
}
