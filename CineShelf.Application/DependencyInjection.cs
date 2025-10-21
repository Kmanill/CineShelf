using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CineShelf.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var serviceTypes = typeof(DependencyInjection).Assembly
            .GetTypes()
            .Where(t =>
                t is { IsClass: true, IsAbstract: false, IsPublic: true } &&
                t.Namespace == "CineShelf.Application.Services" &&
                t.Name.EndsWith("Service", StringComparison.Ordinal));

        foreach (var type in serviceTypes)
        {
            services.TryAddScoped(type);
        }

        return services;
    }
}