using Shared.Infrastructure.HealthChecks;
using Shared.Infrastructure.Observability;
using WorkoutService.Api.Extensions;
using WorkoutService.Application.DependencyInjection;
using WorkoutService.Infrastructure.DependencyInjection;
using WorkoutService.Infrastructure.Persistence.Context;

namespace WorkoutService.Api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddFitnessSerilog("WorkoutService");

        // Add layers
        builder.Services.AddWorkoutInfrastructure(builder.Configuration);
        builder.Services.AddWorkoutApplication();
        builder.Services.AddWorkoutPresentation(builder.Configuration);
        builder.Services.AddFitnessHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("sql-server", tags: [HealthCheckExtensions.ReadyTag]);

        var app = builder.Build();

        app.UseFitnessObservability();

        // Configure the HTTP request pipeline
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
