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
                    return Results.Json(
                        data: new
                        {
                            code = ex.Code,
                            message = ex.Message,
                            traceId = ex.TraceId,
                            timestamp = ex.Timestamp,
                            path = ex.Path
                        },
                        statusCode: StatusCodes.Status404NotFound
                    );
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
                catch (Exception ex)
                {
                    var traceId = Guid.NewGuid().ToString();
                    var timestamp = DateTime.UtcNow;

                    return Results.Json(
                        data: new
                        {
                            code = "INTERNAL_SERVER_ERROR",
                            message = "Внутренняя ошибка сервера",
                            traceId = traceId,
                            timestamp = timestamp,
                            path = $"/api/v1/users/{id}"
                        },
                        statusCode: StatusCodes.Status500InternalServerError
                    );
                }
            })
            .WithName("DeleteUser")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}