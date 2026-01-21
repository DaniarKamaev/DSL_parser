using csharp.Data;
using csharp.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.FraudRules.GetFraudRuleById;

public static class GetFraudRuleByIdEndpoint
{
    public static void GetFraudRuleByIdMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/fraud-rules/{id}", async (
            Guid id,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(new GetFraudRuleByIdRequest { Id = id }, cancellationToken);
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
        .WithName("GetFraudRuleById")
        .Produces<FraudRuleDto>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);
    }
}