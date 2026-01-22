using MediatR;
using Microsoft.AspNetCore.Mvc;
using csharp.Exceptions;
using csharp.Features.Auth.Register;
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
            catch (UnauthorizedException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path),
                    statusCode: StatusCodes.Status401Unauthorized
                );
            }
            catch (ForbiddenException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path),
                    statusCode: StatusCodes.Status423Locked
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Internal error: {ex}");
                var traceId = Guid.NewGuid().ToString();
                
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "INTERNAL_SERVER_ERROR",
                        Message: "Внутренняя ошибка сервера",
                        TraceId: traceId,
                        Timestamp: DateTime.UtcNow,
                        Path: "/api/v1/auth/login"
                    ),
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        })
        .WithName("Login")
        .Produces<AuthResponse>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status423Locked)
        .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}
