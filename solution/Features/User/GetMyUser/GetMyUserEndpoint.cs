using System.Text.Json;
using System.Text.Json.Serialization;
using csharp.Exceptions;
using MediatR;

namespace csharp.Features.User.GetMyUser;

public static class GetMyUserEndpoint
{
    public static void GetMyUserMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users/me", async (
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var path = "/api/v1/users";
            
            try
            {
                var request = new GetMyUserRequest();
                var response = await mediator.Send(request, cancellationToken);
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
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .RequireAuthorization();
    }
}