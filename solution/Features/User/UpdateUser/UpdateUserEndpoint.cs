using System.Text.Json;
using System.Text.Json.Serialization;
using csharp.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.User.UpdateUser;

public static class UpdateUserEndpoint
{
    public static void UpdateUserMap(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/v1/users/me", async (
            [FromBody] UpdateUserRequset requset,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var path = "/api/v1/fraud-rules";
            try
            {
                var response = await mediator.Send(requset, cancellationToken);
                return Results.Ok(response);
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
                return Results.Problem(ex.Message);
            }
        })
        .RequireAuthorization();
    }
}