using csharp.Exceptions;
using csharp.Features.DTO;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.User.UpdateCurrentUser;

public static class UpdateCurrentUserEndpoint
{
    public static void UpdateCurrentUserMap(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/users/{id}", async (
            Guid id,
            IMediator mediator,
            [FromBody] UserUpdateRequest bodyRequest,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var request = new UpdateCurrentUserRequest(
                    UserId: id,
                    FullName: bodyRequest.FullName,
                    Age: bodyRequest.Age,
                    Region: bodyRequest.Region,
                    Gender: bodyRequest.Gender,
                    MaritalStatus: bodyRequest.MaritalStatus,
                    IsActive: bodyRequest.IsActive,
                    Role: bodyRequest.Role
                );
                
                var result = await mediator.Send(request, cancellationToken);
                return Results.Ok(result);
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
                    statusCode: StatusCodes.Status403Forbidden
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
        .WithName("UpdateUser")
        .Produces<UserDto>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
        .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}