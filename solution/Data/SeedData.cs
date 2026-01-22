using csharp.Features.Auth.Register;
using csharp.Models;
using Microsoft.EntityFrameworkCore;

namespace csharp.Data;

public static class SeedData
{
    public static async Task SeedInitialData(AntifraudContext context)
    {
        var adminExists = await context.Users.AnyAsync(u => u.Email == "admin@mail.ru");
        if (!adminExists)
        {
            var adminUser = new User
            {
                Id = Guid.NewGuid(),
                Email = "admin@mail.ru",
                PasswordHash = csharp.Features.Auth.Register.HashCreater.HashPassword("123123123aA!"), // 123123123aA!
                FullName = "Test Test",
                Region = "RU-MOW",
                Gender = "MALE",
                Age = 30,
                MaritalStatus = "SINGLE",
                Role = "ADMIN",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            
            context.Users.Add(adminUser);
            await context.SaveChangesAsync();
        }
        
        if (!await context.FraudRules.AnyAsync())
        {
            var rules = new List<FraudRule>
            {
                new FraudRule
                {
                    Id = Guid.NewGuid(),
                    Name = "High Amount Check",
                    Description = "Block transactions over 10000",
                    DslExpression = "amount > 10000",
                    Enabled = true,
                    Priority = 10,
                    CreatedAt = DateTime.UtcNow
                },
                new FraudRule
                {
                    Id = Guid.NewGuid(),
                    Name = "Young Users High Amount",
                    Description = "Block high amount for users under 21",
                    DslExpression = "amount > 10000 AND user.age < 21",
                    Enabled = true,
                    Priority = 5,
                    CreatedAt = DateTime.UtcNow
                },
                new FraudRule
                {
                    Id = Guid.NewGuid(),
                    Name = "USD Currency Block",
                    Description = "Block all USD transactions",
                    DslExpression = "currency = 'USD'",
                    Enabled = false,
                    Priority = 100,
                    CreatedAt = DateTime.UtcNow
                },
                new FraudRule
                {
                    Id = Guid.NewGuid(),
                    Name = "RUB Only Small Amount",
                    Description = "Only small amounts for RUB",
                    DslExpression = "currency = 'RUB' AND amount > 5000",
                    Enabled = true,
                    Priority = 50,
                    CreatedAt = DateTime.UtcNow
                }
            };
            
            context.FraudRules.AddRange(rules);
            await context.SaveChangesAsync();
        }
    }
}