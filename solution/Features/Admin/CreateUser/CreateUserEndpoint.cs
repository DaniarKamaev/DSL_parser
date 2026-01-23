using csharp.Exceptions;
using csharp.Features.FraudRules.CreateFraudRule;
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
                return Results.Created($"/api/v1/users/{response.user.Id}", response.user);
            }
            catch (ForbiddenException ex)
            {
                return Results.Json(
                    data: new
                    {
                        code = ex.Code,
                        message = ex.Message,
                        traceId = ex.TraceId,
                        timestamp = ex.Timestamp,
                        path = ex.Path
                    },
                    statusCode: StatusCodes.Status403Forbidden
                );
            }
            catch (ConflictException ex)
            {
                return Results.Json(
                    data: new
                    {
                        code = ex.Code,
                        message = ex.Message,
                        traceId = ex.TraceId,
                        timestamp = ex.Timestamp,
                        path = ex.Path
                    },
                    statusCode: StatusCodes.Status409Conflict
                );
            }
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new
                    {
                        code = "VALIDATION_FAILED",
                        message = ex.Message,
                        traceId = Guid.NewGuid().ToString(),
                        timestamp = DateTime.UtcNow,
                        path = "/api/v1/users",
                        fieldErrors = ex.Errors
                    },
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
            catch (Exception ex)
            {
                return Results.Json(
                    data: new
                    {
                        code = "INTERNAL_SERVER_ERROR",
                        message = "Внутренняя ошибка сервера",
                        traceId = Guid.NewGuid().ToString(),
                        timestamp = DateTime.UtcNow,
                        path = "/api/v1/users"
                    },
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        })
        .RequireAuthorization();
    }
}