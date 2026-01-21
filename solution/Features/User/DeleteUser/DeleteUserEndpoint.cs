using csharp.Exceptions;
using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.DeleteUser;

public static class DeleteUserEndpoint
{
    public static void DeleteUserMap(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/users/{id}", async (
                Guid id,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var request = new DeleteUserRequest(id);
                    var response = await mediator.Send(request, cancellationToken);
                    return Results.NoContent();
                }
                catch (NotFoundException ex)
                {
                    return Results.NotFound(new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path
                    ));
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
                catch (Exception ex)
                {
                    var traceId = Guid.NewGuid().ToString();
                    var timestamp = DateTime.UtcNow;

                    //app.ServiceProvider.GetRequiredService<ILogger<Program>>()
                    //    .LogError(ex, "Internal server error. TraceId: {TraceId}", traceId);

                    return Results.Json(
                        data: new ApiErrorResponse(
                            Code: "INTERNAL_SERVER_ERROR",
                            Message: "Внутренняя ошибка сервера",
                            TraceId: traceId,
                            Timestamp: timestamp,
                            Path: "/api/v1/users/{id}"
                        ),
                        statusCode: StatusCodes.Status500InternalServerError
                    );
                }
            })
            .WithName("DeleteUser")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}