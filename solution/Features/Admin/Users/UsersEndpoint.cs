using csharp.Exceptions;
using csharp.Features.Admin.Users;
using MediatR;
using Microsoft.AspNetCore.Mvc;

public static class UsersEndpoint
{
    public static void MapUsersEndpoint(this IEndpointRouteBuilder app)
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
                var error = new
                {
                    code = "VALIDATION_FAILED",
                    message = "Некоторые поля не прошли валидацию",
                    traceId = Guid.NewGuid().ToString(),
                    timestamp = DateTime.UtcNow,
                    path = path,
                    fieldErrors = new[]
                    {
                        new
                        {
                            field = ex.ParamName ?? "query",
                            issue = ex.Message,
                            rejectedValue = ex.ParamName == "size" ? size : page
                        }
                    }
                };

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status422UnprocessableEntity);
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
                    statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                var error = new ApiErrorResponse(
                    Code: "INTERNAL_SERVER_ERROR",
                    Message: "Внутренняя ошибка сервера",
                    TraceId: Guid.NewGuid().ToString(),
                    Timestamp: DateTime.UtcNow,
                    Path: path
                );

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .RequireAuthorization("AdminOnly")
        .WithTags("Users")
        .Produces<UsersResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status500InternalServerError)
        .WithName("GetUsers");
    }
}