using Carter;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using StripeApiWrapper.Api.Data;
using StripeApiWrapper.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Serilog as the backend for ILogger<T>. Console gets everything; errors (and
// above) are also written to a NEW per-day folder: logs/<yyyy-MM-dd>/errors.log
// (via Sinks.Map keyed on the event date), so each day's errors are isolated.
builder.Host.UseSerilog((context, loggerConfig) => loggerConfig
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    // Only Error+ events reach the Map (via this sub-logger), so a dated folder
    // logs/<yyyy-MM-dd>/errors.log is created ONLY on days that actually have an
    // error - quiet days leave no empty folders.
    .WriteTo.Logger(errorLog => errorLog
        .MinimumLevel.Error()
        .WriteTo.Map(
            evt => evt.Timestamp.ToLocalTime().ToString("yyyy-MM-dd"),
            (date, sink) => sink.File(
                Path.Combine("logs", date, "errors.log"),
                shared: true))));

// Carter auto-discovers the ICarterModule endpoints (PaymentModule, WebhookModule).
builder.Services.AddCarter();

// Everything else (Stripe clients, options, DbContext, scanned services, Swagger).
builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

// Create the StripeService database (if missing) and apply migrations on
// startup. Guarded by a configured connection string so the in-process tests
// (which don't set one) skip all database access.
var stripeServiceConnection = builder.Configuration.GetConnectionString("StripeService");
if (!string.IsNullOrWhiteSpace(stripeServiceConnection))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<StripeServiceDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => "Hello World!");
app.MapCarter();

app.Run();

public partial class Program;
