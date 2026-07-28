using System.Text;
using Library.API.Configuration;
using Library.API.Middleware;
using Library.API.Services;
using Library.Domain.Entities;
using Library.Infrastructure;
using Library.Application;
using Library.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/library-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// Configure Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Library Management System API",
        Version = "v1",
        Description = "Enterprise Library Management System API",
        Contact = new OpenApiContact
        {
            Name = "Library Team",
            Email = "support@library.com"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Enter JWT token",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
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

// Configure JWT Settings
var jwtSettings = builder.Configuration.GetSection("JwtSettings");

var secretKey = jwtSettings["SecretKey"]
    ?? throw new InvalidOperationException("JWT Secret Key not configured");

builder.Services.Configure<JwtSettings>(jwtSettings);

var key = Encoding.UTF8.GetBytes(secretKey);

// Add Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,

        IssuerSigningKey = new SymmetricSecurityKey(key),

        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],

        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],

        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,

        ValidAlgorithms = new[]
        {
            SecurityAlgorithms.HmacSha256
        }
    };
});

// Add Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("LibrarianOnly", policy => policy.RequireRole("Admin", "Librarian"));
});

// Register Services
builder.Services.AddScoped<IJwtService, JwtService>();

// Add Infrastructure Layer
builder.Services.AddInfrastructure(builder.Configuration);

// Add Application Layer
builder.Services.AddApplication();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

var app = builder.Build();

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        await dbContext.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while migrating the database");
        throw;
    }
}

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Library API V1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AllowAll");

app.UseMiddleware<GlobalExceptionHandler>();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Seed admin user
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await SeedTestDataAsync(dbContext);
}

await app.RunAsync();

// Add this method to Program.cs
async Task SeedTestDataAsync(ApplicationDbContext context)
{
    // Create admin user if not exists
    if (!context.Users.Any(u => u.Email == "admin@library.com"))
    {
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "admin@library.com",
            PasswordHash = "Admin@123",
            FirstName = "Admin",
            LastName = "User",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
        await context.Users.AddAsync(adminUser);
    }

    // Create librarian user
    if (!context.Users.Any(u => u.Email == "librarian@library.com"))
    {
        var librarianUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "librarian@library.com",
            PasswordHash = "Librarian@123",
            FirstName = "Librarian",
            LastName = "User",
            Role = UserRole.Librarian,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
        await context.Users.AddAsync(librarianUser);
    }

    // Create sample member
    if (!context.Users.Any(u => u.Email == "member@library.com"))
    {
        var memberUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "member@library.com",
            PasswordHash = "Member@123",
            FirstName = "John",
            LastName = "Doe",
            Role = UserRole.Member,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
        await context.Users.AddAsync(memberUser);
        await context.SaveChangesAsync();

        var member = new Member
        {
            Id = Guid.NewGuid(),
            UserId = memberUser.Id,
            MembershipNumber = GenerateMembershipNumber(),
            Phone = "+1234567890",
            Address = "123 Main St, City",
            MembershipDate = DateTime.UtcNow,
            MembershipExpiryDate = DateTime.UtcNow.AddYears(1),
            IsActive = true,
            OutstandingFines = 0,
            MaxBooksAllowed = 5,
            CurrentBorrowedCount = 0,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
        await context.Members.AddAsync(member);
    }

    // Create sample books
    var sampleBooks = new[]
    {
        new { Title = "Clean Code", Author = "Robert C. Martin", ISBN = "978-0132350884", Copies = 3 },
        new { Title = "Domain-Driven Design", Author = "Eric Evans", ISBN = "978-0321125217", Copies = 2 },
        new { Title = "Design Patterns", Author = "Erich Gamma", ISBN = "978-0201633610", Copies = 4 },
        new { Title = "Refactoring", Author = "Martin Fowler", ISBN = "978-0201485677", Copies = 2 },
        new { Title = "The Pragmatic Programmer", Author = "David Thomas", ISBN = "978-0201616224", Copies = 3 }
    };

    foreach (var bookData in sampleBooks)
    {
        if (!context.Books.Any(b => b.ISBN == bookData.ISBN))
        {
            var book = new Book
            {
                Id = Guid.NewGuid(),
                Title = bookData.Title,
                Author = bookData.Author,
                ISBN = bookData.ISBN,
                Publisher = "Sample Publisher",
                PublicationYear = 2000,
                Genre = "Technology",
                Description = $"A comprehensive guide about {bookData.Title}",
                TotalCopies = bookData.Copies,
                AvailableCopies = bookData.Copies,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };
            await context.Books.AddAsync(book);
        }
    }

    await context.SaveChangesAsync();
}

string GenerateMembershipNumber()
{
    var prefix = "LIB";
    var year = DateTime.UtcNow.Year.ToString().Substring(2);
    var random = new Random().Next(10000, 99999).ToString();
    return $"{prefix}-{year}-{random}";
}