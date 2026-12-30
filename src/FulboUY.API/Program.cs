using System.Text;
using FulboUY.API.Configuration;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Services;
using FulboUY.Application.Settings;
using FulboUY.Infrastructure.Data;
using FulboUY.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast if required private configuration is missing (see docs/13-local-configuration.md).
StartupConfigurationValidator.Validate(builder.Configuration);

// Configuración JWT
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret))
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "FulboUY API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header. Ingresa: Bearer {token}",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Base de datos
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        // A paused Azure SQL database rejects connections until it wakes up
        sqlServer => sqlServer.EnableRetryOnFailure()));

// Repositorios
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPlayerProfileRepository, PlayerProfileRepository>();
builder.Services.AddScoped<IMatchRepository, MatchRepository>();
builder.Services.AddScoped<IMatchParticipantRepository, MatchParticipantRepository>();
builder.Services.AddScoped<IInviteLinkRepository, InviteLinkRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// Servicios
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPlayerProfileService, PlayerProfileService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<ITeamBalancingService, TeamBalancingService>();
builder.Services.AddScoped<ICostSplitService, CostSplitService>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.AddAttemptLimits();

// Only the files of the client: compressing answers that mix secrets with what a visitor writes can reveal them
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["text/html", "text/css", "text/javascript", "image/svg+xml"];
});

builder.WebHost.ConfigureKestrel(server =>
{
    // The largest request is a form with a few fields
    server.Limits.MaxRequestBodySize = 64 * 1024;
    server.AddServerHeader = false;
});

var app = builder.Build();

app.UseVisitorAddress();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

// After Swagger, whose page needs scripts that this forbids
app.UseBrowserProtection();

app.UseMiddleware<FulboUY.API.Middleware.GlobalExceptionMiddleware>();
app.UseHttpsRedirection();

// The built client, when it is published in wwwroot
var clientFiles = new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        // The page names the scripts of its own build, so the browser must ask if there is a newer one
        if (context.File.Name == "index.html") context.Context.Response.Headers.CacheControl = "no-cache";
        // The name of these changes with their content
        else if (context.Context.Request.Path.StartsWithSegments("/assets"))
            context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    }
};
app.UseResponseCompression();
app.UseDefaultFiles();
app.UseStaticFiles(clientFiles);

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
// React Router handles the paths, such as /join/<token>; unknown API paths stay 404
app.MapFallbackToFile("{*path:regex(^(?!api/).*$):nonfile}", "index.html", clientFiles);

app.Run();
