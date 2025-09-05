using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;
using TechSub.Billing.Api.Application.Interfaces;
using TechSub.Billing.Api.Application.Services;
using TechSub.Billing.Api.Infrastructure.Data;
using TechSub.Billing.Api.Infrastructure.Data.Repositories;
using TechSub.Billing.Api.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "Billing")
    .WriteTo.Console()
    .WriteTo.Seq(builder.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341")
    .CreateLogger();

builder.Host.UseSerilog();

// Add Entity Framework
builder.Services.AddDbContext<BillingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "techsub",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "techsub-api",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SigningKey"] ?? 
                    "your-256-bit-secret-key-for-jwt-token-generation-replace-in-production"))
        };
    });

builder.Services.AddAuthorization();

// Add Controllers
builder.Services.AddControllers();

// Add Application Services
builder.Services.AddScoped<IPaymentService, PaymentService>();
// Use EnhancedInvoiceService as the main implementation of IInvoiceService
builder.Services.AddScoped<IInvoiceService, EnhancedInvoiceService>();
builder.Services.AddScoped<EnhancedInvoiceService>();

// Add Infrastructure Services (Repositories)
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();

// Add API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "TechSub Billing API",
        Version = "v1",
        Description = "API para processamento de pagamentos e faturas com simulação de 90% de sucesso"
    });
    
    // Add JWT Authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health checks
builder.Services.AddHealthChecks();

// Add Background Services - RabbitMQ Consumer
builder.Services.AddHostedService<SubscriptionEventConsumer>();

var app = builder.Build();

// Configure pipeline
app.UseSerilogRequestLogging();
app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "TechSub Billing API v1");
        c.RoutePrefix = string.Empty; // Serve Swagger UI at app's root
    });
}

// Add authentication & authorization middleware
app.UseAuthentication();
app.UseAuthorization();

// Map Controllers
app.MapControllers();

// Redirect root to Swagger
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

// Health check
app.MapHealthChecks("/health");

// Legacy endpoint for backward compatibility (sempre retorna sucesso)
app.MapPost("/api/charges", () => Results.Ok(new
{
    transactionId = Guid.NewGuid(),
    status = "Success",
    message = "Payment processed successfully"
})).ExcludeFromDescription();

// Database Migration
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
    
    // Wait for database to be ready
    var retries = 0;
    while (retries < 30)
    {
        try
        {
            await context.Database.CanConnectAsync();
            Log.Information("Database connection established");
            break;
        }
        catch
        {
            retries++;
            Log.Warning("Waiting for database... Attempt {Attempt}/30", retries);
            await Task.Delay(2000);
        }
    }
    
    try
    {
        Log.Information("Applying database migrations...");
        await context.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Error applying database migrations");
        throw;
    }
}

Log.Information("Billing API starting on port {Port}", 
    builder.Configuration["ASPNETCORE_URLS"] ?? "http://localhost:5003");

app.Run();


public partial class Program { }
