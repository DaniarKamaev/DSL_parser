using csharp.Exceptions;
using csharp.Features.Admin.Users;
using MediatR;
using Microsoft.AspNetCore.Mvc;

public static class UsersEndpoint
{
    public static void MapUsersEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users", async (
            [FromQuery] int? page,
            [FromQuery] int? size,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var path = "/api/v1/users";

            try
            {
                var pageValue = page ?? 0;
                var sizeValue = size ?? 20;
                
                var request = new UsersRequest(pageValue, sizeValue);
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
                var errorResponse = new
                {
                    code = ex.Code,
                    message = ex.Message,
                    traceId = ex.TraceId,
                    timestamp = ex.Timestamp,
                    path = ex.Path
                };
                
                return Results.Json(
                    data: errorResponse,
                    statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                var error = new
                {
                    code = "INTERNAL_SERVER_ERROR",
                    message = "Внутренняя ошибка сервера",
                    traceId = Guid.NewGuid().ToString(),
                    timestamp = DateTime.UtcNow,
                    path = path
                };

                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status500InternalServerError);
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