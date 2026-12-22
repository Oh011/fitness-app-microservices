using FCEService.Api.Extensions;
using FCEService.Application.DependencyInjection;
using FCEService.Infrastructure.DependencyInjection;
using FCEService.Infrastructure.Persistence.Context;
using Shared.Infrastructure.HealthChecks;
using Shared.Infrastructure.Observability;

namespace FCEService.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.AddFitnessSerilog("FCEService");

            builder.Services.AddFCEInfrastructure(builder.Configuration);
            builder.Services.AddFCEApplication();
            builder.Services.AddFCEPresentation(builder.Configuration);
            builder.Services.AddFitnessHealthChecks()
                .AddDbContextCheck<FCEDbContext>("sql-server", tags: [HealthCheckExtensions.ReadyTag]);

            var app = builder.Build();

            app.UseFitnessObservability();

            // Configure the HTTP request pipeline.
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
}
