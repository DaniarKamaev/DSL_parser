using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using csharp.Exceptions;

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
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "VALIDATION_FAILED",
                        Message: "Ошибка валидации полей",
                        TraceId: Guid.NewGuid().ToString(),
                        Timestamp: DateTime.UtcNow,
                        Path: "/api/v1/auth/register"
                        //Details = ex.Errors
                    ),
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
            catch (ConflictException ex)
            {
                return Results.Conflict(new ApiErrorResponse(
                    Code: ex.Code,
                    Message: ex.Message,
                    TraceId: ex.TraceId,
                    Timestamp: ex.Timestamp,
                    Path: ex.Path
                ));
            }
            catch (Exception ex)
            {
                var traceId = Guid.NewGuid().ToString();
                Console.WriteLine($"Register error: {ex}");
                
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "INTERNAL_SERVER_ERROR",
                        Message: "Внутренняя ошибка сервера",
                        TraceId: traceId,
                        Timestamp: DateTime.UtcNow,
                        Path: "/api/v1/auth/register"
                    ),
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        })
        .WithName("Register")
        .Produces<AuthResponse>(StatusCodes.Status201Created)
        .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
        .Produces<ApiErrorResponse>(StatusCodes.Status422UnprocessableEntity)
        .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}