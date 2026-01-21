using csharp.Exceptions;
using MediatR;

namespace csharp.Features.FraudRules.GetFraudRules;

public static class GetFraudRulesEndpoint
{
    public static void GetFraudRulesMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/fraud-rules", async (
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var result = await mediator.Send(new GetFraudRulesRequest(), cancellationToken);
                    return Results.Ok(result);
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
            .WithName("GetFraudRules")
            .Produces<List<FraudRuleDto>>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden);
    }
}