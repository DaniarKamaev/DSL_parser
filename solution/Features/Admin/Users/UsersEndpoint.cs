using System.Text.Json;
using System.Text.Json.Serialization;
using csharp.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.Admin.Users;

public static class UsersEndpoint
{
    public static void UsersMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users", async (
            [FromQuery] int size,
            [FromQuery] int page,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var path = "/api/v1/users";

            try
            {
                var request = new UsersRequest(page, size);
                var response = await mediator.Send(request, ct);
                return Results.Ok(response);
            }
            catch (ArgumentException ex)
            {
                var error = new CustomErrorResponse(
                    Code: "VALIDATION_ERROR",
                    Message: ex.Message,
                    TraceId: Guid.NewGuid().ToString(),
                    Timestamp: DateTime.UtcNow,
                    Path: path
                );

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    options: options);
            }
            catch (UnauthorizedAccessException ex)
            {
                var error = new CustomErrorResponse(
                    Code: "UNAUTHORIZED",
                    Message: "Токен отсутствует или невалиден",
                    TraceId: Guid.NewGuid().ToString(),
                    Timestamp: DateTime.UtcNow,
                    Path: path
                );

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status401Unauthorized,
                    options: options);
            }
            catch (CastomException ex)
            {
                var errorResponse = new
                {
                    code = "FORBIDDEN",
                    message = ex.Message,
                    traceId = Guid.NewGuid().ToString(),
                    timestamp = DateTime.UtcNow,
                    path = path
                };

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                return Results.Json(
                    data: errorResponse,
                    statusCode: StatusCodes.Status403Forbidden,
                    options: options);
            }
            catch (Exception ex)
            {
                var error = new CustomErrorResponse(
                    Code: "INTERNAL_SERVER_ERROR",
                    Message: "Внутренняя ошибка сервера",
                    TraceId: Guid.NewGuid().ToString(),
                    Timestamp: DateTime.UtcNow,
                    Path: path
                );

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status500InternalServerError,
                    options: options);
            }

        })
        .RequireAuthorization()
        .WithTags("Users")
        .Produces<UsersResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status500InternalServerError)
        .WithName("GetUsers");
    }
}