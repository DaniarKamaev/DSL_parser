using System.Text;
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
builder.Services.AddScoped<RuleEvaluator>();
builder.Services.AddScoped<DslParser>();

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

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Health check
app.MapGet("/api/v1/ping", () => Results.Json(new { status = "ok" }));

// Регистрация всех эндпоинтов
// Auth
app.RegisterMap();
app.LoginMap();

// Users
app.UsersMap();
app.CreateUserMap();
app.GetMyUserMap();
app.UpdateUserMap();
app.GetCurrentUserMap();
app.UpdateCurrentUserMap();
app.DeleteUserMap();

// Fraud Rules
app.GetFraudRulesMap();
app.GetFraudRuleByIdMap();
app.CreateFraudRuleMap();
app.UpdateFraudRuleMap();
app.DeleteFraudRuleMap();
app.ValidateDslMap();

// Transactions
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