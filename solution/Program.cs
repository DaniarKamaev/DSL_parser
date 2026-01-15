using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/ping", () => Results.Json(new { status = "ok" }));

var serverPort = Environment.GetEnvironmentVariable("SERVER_PORT");
if (string.IsNullOrWhiteSpace(serverPort))
{
    Console.Error.WriteLine("missed SERVER_PORT env (export smth like '8080')");
    return;
}

app.Urls.Add($"http://0.0.0.0:{serverPort}");

Console.WriteLine($"server has been started on 0.0.0.0:{serverPort}");

app.Run();
