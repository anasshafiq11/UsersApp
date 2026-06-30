using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using System.Text.Json.Serialization;
using Users.API.Data;
using Users.API.Extensions;
using Users.API.Middlewares;
using Users.API.Models.DTOs.Response;

//  Serilog bootstrap logger 
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Users API...");

    var builder = WebApplication.CreateBuilder(args);

    //Console.WriteLine("Connection String:");
    //Console.WriteLine(builder.Configuration.GetConnectionString("DefaultConnection"));
    //Console.WriteLine();
    //Console.WriteLine("Configuration Providers:");
    //foreach (var provider in ((IConfigurationRoot)builder.Configuration).Providers)
    //{
    //    Console.WriteLine(provider);
    //}

    //  Serilog 
    builder.Host.UseSerilog((context, services, configuration) =>
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File(
                path: "Logs/users-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}"));

    //  Services 
    builder.Services
        .AddDatabase(builder.Configuration)
        .AddIdentityServices()
        .AddJwtAuthentication(builder.Configuration)
        .AddApplicationServices(builder.Configuration)
        .AddSwaggerDocumentation()
        .AddCorsPolicy();

    builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

    builder.Services.Configure<ApiBehaviorOptions>(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return new BadRequestObjectResult(ApiResponse.BadRequest("One or more validation errors occurred.", errors));
        };
    });

    builder.Services.AddEndpointsApiExplorer();


    // Require authentication globally
    builder.Services.AddAuthorization(options =>
    {
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser().Build();
    });

    var app = builder.Build();

    //  Seed database 
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Database.MigrateAsync();
    }
    await DatabaseSeeder.SeedAsync(app.Services);

    //  Middleware pipeline 

    app.UseGlobalExceptionHandler();   // catches all unhandled exceptions
    app.UseSerilogRequestLogging();    // Serilog HTTP request logging
    app.UseRequestLogging();           // custom detailed request logging

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
            options.RoutePrefix = string.Empty;
            options.DisplayRequestDuration();
        });
    }

    app.UseHttpsRedirection();
    app.UseCors("AllowAll"); 

    app.UseAuthentication(); 
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
