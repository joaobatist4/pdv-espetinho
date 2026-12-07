using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PdvEspetinho.Application;
using PdvEspetinho.Application.Common;
using PdvEspetinho.Application.Common.Interfaces;
using PdvEspetinho.Application.Interfaces.Services;
using PdvEspetinho.Api.Hubs;
using PdvEspetinho.Api.Middleware;
using PdvEspetinho.Api.Services;
using PdvEspetinho.Infra.Data;
using PdvEspetinho.Infra.Data.Context;
using PdvEspetinho.Infra.Data.Seed;
using PdvEspetinho.Infra.Services;
using PdvEspetinho.QueryStack;

var builder = WebApplication.CreateBuilder(args);

const string ServiceName = "pdv-espetinho-api";
var otlpEndpoint = new Uri(builder.Configuration["Otel:Endpoint"] ?? "http://localhost:4317");

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(ServiceName))
    .WithTracing(tracing => tracing
        .AddSource("Npgsql")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = otlpEndpoint))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfraData(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddInfraServices();
builder.Services.AddQueryStack(builder.Configuration);

builder.Services.AddSignalR();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IOrderKitchenNotifier, KitchenHubNotifier>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthenticatedUser>(sp =>
{
    var user = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;
    return new AuthenticatedUser
    {
        Id = Guid.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty,
        Name = user?.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
        Email = user?.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
        Role = user?.FindFirstValue("role") ?? string.Empty,
    };
});

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                var path = ctx.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs"))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationContext>();
    await DataSeeder.SeedAsync(context);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<KitchenHub>("/hubs/kitchen");
app.MapPrometheusScrapingEndpoint();

app.Run();
