using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shop.Api.Coffee;
using Shop.Api.Configuration;
using Shop.Api.Errors;
using Shop.Api.HealthChecks;
using Shop.Application.Catalog;
using Shop.Application.Catalog.ChangeBagPrice;
using Shop.Application.Catalog.PublishCoffee;
using Shop.Application.Catalog.RetireCoffee;
using Shop.Domain;
using Shop.Domain.Catalog;
using Shop.Infrastructure;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Services.AddOptions<RoasterySettings>()
    .Bind(builder.Configuration.GetSection(RoasterySettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<PublishCoffeeHandler>();
builder.Services.AddScoped<RetireCoffeeHandler>();
builder.Services.AddScoped<ChangeBagPriceHandler>(); 


builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var shopDb = scope.ServiceProvider.GetRequiredService<ShopDb>();
        await SampleCoffees.SeedAsync(shopDb);
    }
}

app.UseHttpsRedirection();

var catalog = app.MapGroup("/catalog");

catalog.MapGet("/published-coffees", async (ICoffeeRepository coffeeRepository, CancellationToken ct) =>
{
    return await coffeeRepository.ListPublishedAsync(ct);
});

catalog.MapPost("/coffees/{id:guid}/publish", async Task<Results<NoContent, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>>> (Guid id, PublishCoffeeHandler handler, CancellationToken ct) =>
{
    try
    {
        bool found = await handler.HandleAsync(id, ct);
        return found
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new ApiError("Coffee not found", $"Coffee {id} does not exist.", "coffee.not-found"));
    }
    catch (DomainException e)
    {
        return TypedResults.UnprocessableEntity(new ApiError("Business rule broken", e.Message, e.Code));
    }
    catch (CoffeeConflictException)
    {
        return TypedResults.Conflict(new ApiError("Coffee was changed by someone else", "Reload the coffee and try again.", "coffee.conflict"));
    }
});

catalog.MapPost("/coffees/{id:guid}/retire", async Task<Results<NoContent, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>>> (Guid id, RetireCoffeeHandler handler, CancellationToken ct) =>
{
    try
    {
        bool found = await handler.HandleAsync(id, ct);
        return found
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new ApiError("Coffee not found", $"Coffee {id} does not exist.", "coffee.not-found"));
    }
    catch (DomainException e)
    {
        return TypedResults.UnprocessableEntity(new ApiError("Business rule broken", e.Message, e.Code));
    }
    catch (CoffeeConflictException)
    {
        return TypedResults.Conflict(new ApiError("Coffee was changed by someone else", "Reload the coffee and try again.", "coffee.conflict"));
    }
});

catalog.MapPut("/coffees/{id:guid}/prices/{size}", async Task<Results<NoContent, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>>> (Guid id, BagSize size, ChangeBagPriceRequest payload, ChangeBagPriceHandler handler, CancellationToken ct) =>
{
    try
    {
        bool found = await handler.HandleAsync(id, size, payload.Amount, ct);
        return found
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new ApiError("Coffee not found", $"Coffee {id} does not exist.", "coffee.not-found"));
    }
    catch (DomainException e)
    {
        return TypedResults.UnprocessableEntity(new ApiError("Business rule broken", e.Message, e.Code));
    }
    catch (CoffeeConflictException)
    {
        return TypedResults.Conflict(new ApiError("Coffee was changed by someone else", "Reload the coffee and try again.", "coffee.conflict"));
    }
});

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteJson,
    ResultStatusCodes = new Dictionary<HealthStatus, int>(HealthStatusCodes.ByStatus),
});

app.Run();
