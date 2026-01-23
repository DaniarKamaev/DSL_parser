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
        app.MapPut("/api/v1/users/me", async (
            [FromBody] UpdateUserRequset request,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var path = "/api/v1/users/me";
            try
            {
                var response = await mediator.Send(request, cancellationToken);
                return Results.Ok(response);
            }
            catch (UnauthorizedException ex) when (ex.Code == "USER_INACTIVE")
            {
                var error = new ApiErrorResponse(
                    Code: ex.Code,
                    Message: ex.Message,
                    TraceId: ex.TraceId,
                    Timestamp: ex.Timestamp,
                    Path: path
                );
                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status423Locked);
            }
            catch (NotFoundException ex)
            {
                var error = new ApiErrorResponse(
                    Code: ex.Code,
                    Message: ex.Message,
                    TraceId: ex.TraceId,
                    Timestamp: ex.Timestamp,
                    Path: path
                );
                return Results.Json(
                    data: error,
                    statusCode: StatusCodes.Status404NotFound);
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
        .RequireAuthorization();
    }
}