using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using csharp.Data;
using csharp.Features.Admin.CreateUser;
using csharp.Features.Admin.Users;
using csharp.Features.Auth;
using csharp.Features.Auth.Login;
using csharp.Features.Auth.Register;
using csharp.Features.DSL;
using csharp.Features.FraudRules;
using csharp.Features.FraudRules.CreateFraudRule;
using csharp.Features.FraudRules.DeleteFraudRule;
using csharp.Features.FraudRules.GetFraudRuleById;
using csharp.Features.FraudRules.GetFraudRules;
using csharp.Features.FraudRules.UpdateFraudRule;
using csharp.Features.FraudRules.ValidateDsl;
using csharp.Features.Transactions;
using csharp.Features.Transactions.CreateTransaction;
using csharp.Features.Transactions.CreateTransactionBatch;
using csharp.Features.Transactions.GetTransactionById;
using csharp.Features.Transactions.GetTransactions;
using csharp.Features.User.DeleteUser;
using csharp.Features.User.GetCurrentUser;
using csharp.Features.User.GetMyUser;
using csharp.Features.User.UpdateCurrentUser;
using csharp.Features.User.UpdateUser;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AntifraudContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<Func<string, DslParser>>(serviceProvider => 
    input => new DslParser(input));
builder.Services.AddScoped<ValidateDslHandler>();

builder.Services.AddScoped<RuleEvaluator>();
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        var jwtSettings = builder.Configuration.GetSection("Jwt");
        var key = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"JWT Authentication failed: {context.Exception.Message}");
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Console.WriteLine("JWT Token validated successfully");
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => 
        policy.RequireRole("ADMIN"));
    
    options.AddPolicy("UserOnly", policy => 
        policy.RequireRole("USER"));
    
    options.AddPolicy("AdminOrUser", policy => 
        policy.RequireRole("ADMIN", "USER"));
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AntifraudContext>();
    
    try
    {
        await dbContext.Database.EnsureCreatedAsync();
        Console.WriteLine("Database created/ensured");
        
        var canConnect = await dbContext.Database.CanConnectAsync();
        if (canConnect)
        {
            Console.WriteLine("Database connection successful");
            
            await SeedData.SeedInitialData(dbContext);
        }
        else
        {
            Console.WriteLine("Cannot connect to database");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database error: {ex.Message}");
        throw;
    }
}


app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/v1/ping", () => Results.Json(new { status = "ok" }));

app.RegisterMap();
app.LoginMap();

app.MapUsersEndpoint();
app.CreateUserMap();
app.GetMyUserMap();
app.UpdateUserMap();
app.GetCurrentUserMap();
app.UpdateCurrentUserMap();
app.DeleteUserMap();

app.GetFraudRulesMap();
app.GetFraudRuleByIdMap();
app.CreateFraudRuleMap();
app.UpdateFraudRuleMap();
app.DeleteFraudRuleMap();
app.ValidateDslMap();

app.Use(async (context, next) =>
{
    Console.WriteLine($"Request: {context.Request.Method} {context.Request.Path}");
    await next();
});

app.CreateTransactionMap();
app.GetTransactionsMap();
app.GetTransactionByIdMap();
app.CreateTransactionBatchMap();

// TODO: Добавить эндпоинты статистики

var serverPort = Environment.GetEnvironmentVariable("SERVER_PORT");
if (string.IsNullOrWhiteSpace(serverPort))
{
    Console.Error.WriteLine("missed SERVER_PORT env (export smth like '8080')");
    return;
}

app.Urls.Add($"http://0.0.0.0:{serverPort}");

Console.WriteLine($"server has been started on 0.0.0.0:{serverPort}");

app.Run();