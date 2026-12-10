using System.Diagnostics;
using System.Text.Json;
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

catalog.MapGet("/published-coffees", async Task<Results<Ok<IReadOnlyList<Coffee>>, InternalServerError<ApiError>>> (ICoffeeRepository coffeeRepository, HttpContext httpContext, ILogger<Program> logger, CancellationToken ct) =>
{
    try
    {
        return TypedResults.Ok(await coffeeRepository.ListPublishedAsync(ct));
    }
    catch (Exception e)
    {
        string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        logger.LogError(e, "Unhandled error. TraceId: {TraceId}", traceId);
        return TypedResults.InternalServerError(new ApiError("Internal server error", "Something went wrong on our side. Quote the traceId when you report it.", "server.error", traceId));
    }
});

catalog.MapPost("/coffees/{id:guid}/publish", async Task<Results<NoContent, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>, InternalServerError<ApiError>>> (Guid id, PublishCoffeeHandler handler, HttpContext httpContext, ILogger<Program> logger, CancellationToken ct) =>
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
    catch (Exception e)
    {
        string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        logger.LogError(e, "Unhandled error. TraceId: {TraceId}", traceId);
        return TypedResults.InternalServerError(new ApiError("Internal server error", "Something went wrong on our side. Quote the traceId when you report it.", "server.error", traceId));
    }
});

catalog.MapPost("/coffees/{id:guid}/retire", async Task<Results<NoContent, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>, InternalServerError<ApiError>>> (Guid id, RetireCoffeeHandler handler, HttpContext httpContext, ILogger<Program> logger, CancellationToken ct) =>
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
    catch (Exception e)
    {
        string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        logger.LogError(e, "Unhandled error. TraceId: {TraceId}", traceId);
        return TypedResults.InternalServerError(new ApiError("Internal server error", "Something went wrong on our side. Quote the traceId when you report it.", "server.error", traceId));
    }
});

// size and the body arrive raw (string, HttpRequest) and are parsed here by hand:
// with BagSize and ChangeBagPriceRequest as parameters the framework parses them
// before this lambda runs, so a bad value never reaches the try below (cases c and d).
catalog.MapPut("/coffees/{id:guid}/prices/{size}", async Task<Results<NoContent, BadRequest<ApiError>, NotFound<ApiError>, UnprocessableEntity<ApiError>, Conflict<ApiError>, InternalServerError<ApiError>>> (Guid id, string size, HttpRequest request, ChangeBagPriceHandler handler, ILogger<Program> logger, CancellationToken ct) =>
{
    try
    {
        // Enum.TryParse also accepts a number ("7"), so IsDefined rejects sizes the enum does not have.
        if (!Enum.TryParse(size, out BagSize bagSize) || !Enum.IsDefined(bagSize))
        {
            return TypedResults.BadRequest(new ApiError("Bag size not sold", $"'{size}' is not a bag size. Use one of: {string.Join(", ", Enum.GetNames<BagSize>())}.", "request.bag-size-unknown"));
        }

        if (!request.HasJsonContentType())
        {
            return TypedResults.BadRequest(new ApiError("Body is not JSON", "Send the body as application/json.", "request.not-json"));
        }

        ChangeBagPriceRequest? payload;
        try
        {
            payload = await request.ReadFromJsonAsync<ChangeBagPriceRequest>(ct);
        }
        catch (JsonException)
        {
            payload = null;
        }
        if (payload is null)
        {
            return TypedResults.BadRequest(new ApiError("Body is not valid", "The body must be a JSON object like { \"amount\": 12.50 }.", "request.body-invalid"));
        }

        bool found = await handler.HandleAsync(id, bagSize, payload.Amount, ct);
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
    catch (Exception e)
    {
        string traceId = Activity.Current?.Id ?? request.HttpContext.TraceIdentifier;
        logger.LogError(e, "Unhandled error. TraceId: {TraceId}", traceId);
        return TypedResults.InternalServerError(new ApiError("Internal server error", "Something went wrong on our side. Quote the traceId when you report it.", "server.error", traceId));
    }
});

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteJson,
    ResultStatusCodes = new Dictionary<HealthStatus, int>(HealthStatusCodes.ByStatus),
});

app.Run();
