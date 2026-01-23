using csharp.Exceptions;
using MediatR;

namespace csharp.Features.User.GetCurrentUser;

public static class GetCurrentUserEndpoint
{
    public static void GetCurrentUserMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users/{id}", async (
            Guid id,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var request = new GetCurrentUserRequest(id);
                var response = await mediator.Send(request, cancellationToken);
                return Results.Ok(response);
            }
            catch (NotFoundException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path),
                    statusCode: StatusCodes.Status404NotFound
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
                    statusCode: StatusCodes.Status403Forbidden
                );
            }
            catch (Exception ex)
            {
                var traceId = Guid.NewGuid().ToString();
                var timestamp = DateTime.UtcNow;
                
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "INTERNAL_SERVER_ERROR",
                        Message: "Внутренняя ошибка сервера",
                        TraceId: traceId,
                        Timestamp: timestamp,
                        Path: $"/api/v1/users/{id}"
                    ),
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        })
        .RequireAuthorization();
    }
}