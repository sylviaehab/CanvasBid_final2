using CanvasBid.Data;
using CanvasBid.DTOS.UserDtos;
using CanvasBid.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using CanvasBid.Services;
using CanvasBid.Mappings;
using Microsoft.OpenApi.Models; // Fix for OpenAPI build errors
using CanvasBid.SignalR; // Hub namespace
using CanvasBid.Services.Implementations;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// ===== CONFIGURATION =====
var configuration = builder.Configuration;
var jwtSettings = configuration.GetSection("Jwt");
var jwtSecret = jwtSettings["Secret"];
var jwtIssuer = jwtSettings["Issuer"];
var jwtAudience = jwtSettings["Audience"];

// ===== DATABASE CONFIGURATION =====
builder.Services.AddDbContext<CanvasBidDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlServerOptions => sqlServerOptions.CommandTimeout(30)
    )
);

// ===== REPOSITORY REGISTRATION =====
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IArtworkRepository, ArtworkRepository>();
builder.Services.AddScoped<IBidRepository, BidRepository>();
builder.Services.AddScoped<IWatchlistItemRepository, WatchlistItemRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();

// ===== SERVICE REGISTRATION =====
builder.Services.AddScoped<IAuthServices, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IArtworkService, ArtworkService>();
builder.Services.AddScoped<IBidService, BidService>();
builder.Services.AddScoped<IWatchlistService, WatchlistService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IArtistService, ArtistService>();
builder.Services.AddScoped<SignalRNotificationService>();
builder.Services.AddHostedService<AuctionFinalizerService>();

// ===== AUTOMAPPER CONFIGURATION =====
builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);

// ===== JWT AUTHENTICATION CONFIGURATION =====
if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("JWT Secret is missing. Configure Jwt:Secret in appsettings.");
}

var key = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = ClaimTypes.Role,
        NameClaimType = ClaimTypes.NameIdentifier
    };

    // For SignalR with JWT
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/auctionHub"))
            {
                context.Token = accessToken;
            }
            
            return Task.CompletedTask;
        }
    };
});

// ===== AUTHORIZATION CONFIGURATION =====
builder.Services.AddAuthorization();

// ===== CORS CONFIGURATION =====
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true) // Allow any origin with credentials
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials(); // Required for SignalR
    });
});

// ===== SIGNALR CONFIGURATION =====
builder.Services.AddSignalR();

// ===== CONTROLLERS & SWAGGER =====
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Configure API Behavior to simplify error responses (remove URLs from validation errors)
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressMapClientErrors = true;
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray()
            );

        return new BadRequestObjectResult(new
        {
            error = "Validation failed",
            details = errors
        });
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CanvasBid API",
        Version = "v1",
        Description = "Online Art Auction Platform API with Real-time Bidding",
        Contact = new OpenApiContact
        {
            Name = "CanvasBid Support",
            Email = "support@canvasbid.com"
        }
    });

    // Add JWT Bearer to Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT as: Bearer {token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

    // Add XML comments for documentation
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// ===== BUILD APPLICATION =====
var app = builder.Build();

// ===== DATABASE INITIALIZATION =====
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CanvasBidDbContext>();
    
    try
    {
        // Apply migrations and seed the database
        await DbInitializer.InitializeAsync(dbContext);
        Console.WriteLine("✅ Database migrations and initialization completed successfully");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Database initialization failed: {ex.Message}");
    }
}

// ===== MIDDLEWARE PIPELINE =====

// Swagger documentation (Development only)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CanvasBid API v1");
        options.RoutePrefix = string.Empty; // Make Swagger the default page
    });
}

// HTTPS redirection
app.UseHttpsRedirection();

// Routing
app.UseRouting();

// CORS
app.UseCors("AllowAll");

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Map endpoints
app.MapControllers();
app.MapHub<AuctionHub>("/auctionHub"); // SignalR Hub endpoint

// ===== ERROR HANDLING =====
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        
        var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        var originalMessage = exceptionHandlerPathFeature?.Error.Message ?? "An internal server error occurred.";
        
        // Strictly sanitize: remove any technical URLs or path-like strings
        var sanitizedMessage = System.Text.RegularExpressions.Regex.Replace(
            originalMessage, 
            @"(http[s]?://[^\s]*)|([a-zA-Z]:\\[^\s]*)|(/[^\s]*/[^\s]*)", 
            "[HIDDEN]");

        await context.Response.WriteAsJsonAsync(new
        {
            error = "Server Error",
            details = app.Environment.IsDevelopment() ? sanitizedMessage : "Please contact support if the issue persists.",
            timestamp = DateTime.UtcNow
        });
    });
});

// ===== RUN APPLICATION =====
Console.WriteLine("🚀 Starting CanvasBid API...");
app.Run();
