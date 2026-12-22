using NutritionService.Api.Extensions;
using NutritionService.Application.DependencyInjection;
using NutritionService.Infrastructure.DependencyInjection;
using NutritionService.Infrastructure.Persistence.Context;
using Shared.Infrastructure.HealthChecks;
using Shared.Infrastructure.Observability;

namespace NutritionService.Api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddFitnessSerilog("NutritionService");

        builder.Services.AddNutritionInfrastructure(builder.Configuration);
        builder.Services.AddNutritionApplication();
        builder.Services.AddNutritionPresentation(builder.Configuration);
        builder.Services.AddFitnessHealthChecks()
            .AddDbContextCheck<NutritionDbContext>("sql-server", tags: [HealthCheckExtensions.ReadyTag]);

        var app = builder.Build();

        app.UseFitnessObservability();

        app.UseSwagger();
        app.UseSwaggerUI();

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapFitnessHealthChecks();
        app.MapControllers();

        await app.SeedDatabaseAsync();

        app.Run();
    }
}
