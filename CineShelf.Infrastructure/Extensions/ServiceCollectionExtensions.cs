using CineShelf.Application.Abstractions;
using CineShelf.Infrastructure.Dependencies.Tmdb;
using CineShelf.Infrastructure.Repositories;
using CineShelf.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CineShelf.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCineShelfInfrastructure(
        this IServiceCollection services,
        string? appFolderName = "CineShelf",
        string? sqliteConnectionString = null)
    {
        services.AddScoped<IMovieRepository, EfMovieRepository>();
        services.AddScoped<IGenreRepository, EfGenreRepository>();

        if (!string.IsNullOrWhiteSpace(sqliteConnectionString))
        {
            services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(sqliteConnectionString));
        }
        else
        {
            services.AddDbContext<AppDbContext>();
        }

        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IUserLibraryRepository, EfUserLibraryRepository>();

        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();

        return services;
    }

    public static IServiceCollection AddTmdbCatalog(
        this IServiceCollection services,
        string? apiKey = null)
    {
        var key = TmdbOptions.GetApiKey(apiKey);

        services.AddSingleton<IExternalMovieCatalog>(sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            return new TmdbMovieCatalog(key, db);
        });
        return services;
    }
}