using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using MundialProde.Data;
using MundialProde.Services;

// Treat all DateTime values as UTC (required for Npgsql/PostgreSQL)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger with JWT auth support and duplicate schema fix
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Prode Mundial 2026 API",
        Version = "v1",
        Description = "API del sistema de pronósticos del Mundial FIFA 2026"
    });

    // Fix: use full type name to avoid duplicate record name collisions
    c.CustomSchemaIds(type => type.FullName?.Replace("+", "_") ?? type.Name);

    // Add JWT bearer auth to Swagger UI
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegá tu token JWT aquí (sin el prefijo 'Bearer')"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? throw new InvalidOperationException("No se encontró la connection string. Configurá 'ConnectionStrings:DefaultConnection' en appsettings.json.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidateAudience = true,
            ValidateLifetime = true, ValidateIssuerSigningKey = true,
            ValidIssuer  = builder.Configuration["Jwt:Issuer"]  ?? "MundialProde",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "MundialProdeUsers",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]
                    ?? "MundialProdeSecretKey2026SuperLargo!"))
        };
    });

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// HttpClient for API-Football
builder.Services.AddHttpClient("apifootball", c =>
{
    c.Timeout = TimeSpan.FromSeconds(15);
    c.DefaultRequestHeaders.Add("Accept", "application/json");
});

// HttpClient for Resend email API
builder.Services.AddHttpClient("resend", c =>
{
    c.Timeout = TimeSpan.FromSeconds(10);
    c.DefaultRequestHeaders.Add("Accept", "application/json");
});

// Application services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddScoped<IPredictionService, PredictionService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<ISeedService, SeedService>();
builder.Services.AddSingleton<IFeaturesService, FeaturesService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IApiFootballService, ApiFootballService>();

// Background services
builder.Services.AddHostedService<NotificationBackgroundService>();
builder.Services.AddHostedService<ApiFootballBackgroundService>();

var app = builder.Build();

// Swagger always available (all environments)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Prode Mundial 2026 API v1");
    c.RoutePrefix = "swagger";
    c.DocumentTitle = "Prode Mundial 2026 — API";
    c.DisplayRequestDuration();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db   = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    var seed = scope.ServiceProvider.GetRequiredService<ISeedService>();
    await seed.SeedAsync();
}

app.Run();
