using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void LoginMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/login", async (
            [FromBody] LoginRequest request,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var response = await mediator.Send(request, cancellationToken);
                return Results.Ok(response);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        });
    }
    
}