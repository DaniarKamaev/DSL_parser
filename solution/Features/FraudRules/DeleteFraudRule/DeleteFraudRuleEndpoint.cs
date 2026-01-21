using csharp.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.FraudRules.DeleteFraudRule;

public static class DeleteFraudRuleEndpoint
{
    public static void DeleteFraudRuleMap(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/fraud-rules/{id}", async (
            Guid id,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await mediator.Send(new DeleteFraudRuleRequest { Id = id }, cancellationToken);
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
        })
        .RequireAuthorization()
        .WithName("DeleteFraudRule")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);
    }
}