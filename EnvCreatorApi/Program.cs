using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EnvCreatorApi.Data;
using EnvCreatorApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var jwtSecretKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Secret Key must be configured");

// Configure database context with MySQL provider
builder.Services.AddDbContext<EnvCreatorContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var serverVersion = ServerVersion.AutoDetect(connectionString);
    options.UseMySql(connectionString, serverVersion);
});

// Configure ASP.NET Core Identity with custom user and role
builder.Services.AddIdentity<User, IdentityRole>(identityOptions =>
{
    // Configure password requirements for security
    identityOptions.Password.RequireDigit = true;
    identityOptions.Password.RequiredLength = 10;
    identityOptions.Password.RequireNonAlphanumeric = true;
    identityOptions.Password.RequireUppercase = true;
    identityOptions.Password.RequireLowercase = true;
    
    // User settings
    identityOptions.User.RequireUniqueEmail = false;
    identityOptions.SignIn.RequireConfirmedEmail = false;
})
.AddEntityFrameworkStores<EnvCreatorContext>()
.AddDefaultTokenProviders();

// Configure JWT Bearer authentication
builder.Services.AddAuthentication(authOptions =>
{
    authOptions.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    authOptions.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(jwtOptions =>
{
    jwtOptions.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
        ClockSkew = TimeSpan.Zero,
        ValidateLifetime = true
    };
});

// Add authorization services
builder.Services.AddAuthorization(authorizationOptions =>
{
    authorizationOptions.AddPolicy("AuthenticatedUser", policy =>
        policy.RequireAuthenticatedUser());
});

// Configure controllers with JSON options
builder.Services.AddControllers()
    .AddJsonOptions(jsonOptions =>
    {
        jsonOptions.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        jsonOptions.JsonSerializerOptions.WriteIndented = false;
    });

var app = builder.Build();

// Apply database migrations on startup
using (var serviceScope = app.Services.CreateScope())
{
    var dbContext = serviceScope.ServiceProvider.GetRequiredService<EnvCreatorContext>();
    Console.WriteLine("Database migraties worden toegepast...");
    try
    {
        dbContext.Database.Migrate();
        Console.WriteLine("Database migraties succesvol toegepast.");
    }
    catch (Exception migrationError)
    {
        Console.WriteLine($"Fout bij het toepassen van database migraties: {migrationError.Message}");
    }
}

// Configure HTTP request pipeline
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
