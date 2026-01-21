using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens.Experimental;

namespace csharp.Features.Auth.Register;

public static class RegisterEndpoint
{
    public static void RegisterMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/register", async (
            [FromBody] RegisterRequest request,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var response = await mediator.Send(request, cancellationToken);
                return Results.Created("/api/v1/auth/register", response);
            }
            /*catch (ValidationException ex)
            {
                return Results.UnprocessableEntity(new ValidationError
                {

                });
            }*/
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });
    }
}