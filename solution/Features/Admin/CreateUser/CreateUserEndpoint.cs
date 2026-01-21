using csharp.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.Admin.CreateUser;

public static class CreateUserEndpoint
{
    public static void CreateUserMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/users", async (
            [FromBody] CreateUserRequest request,
            IMediator mediator,
            CancellationToken ct) =>
        {
            try
            {
                var response = await mediator.Send(request, ct);
                return Results.Created("/api/v1/auth/register", response);
            } catch (CastomException ex)
            {
                return Results.BadRequest(ex.Message);
            } catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });
    }
}