using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Shop.Application.Catalog;
using Shop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Shop.Infrastructure;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructure(IConfiguration configuration)
        {
            services.AddOptions<DatabaseSettings>()
                .Bind(configuration.GetSection(DatabaseSettings.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton((sp) =>
            {
                DatabaseSettings settings = sp.GetRequiredService<IOptions<DatabaseSettings>>().Value;
                return NpgsqlDataSource.Create(settings.ConnectionString);
            });

            services.AddDbContext<ShopDb>((sp, o) =>
                o.UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>()));    

            services.AddScoped<ICoffeeRepository, CoffeeRepository>(); 

            return services;
        }
    }
}