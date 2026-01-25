using csharp.Exceptions;
using csharp.Features.DTO;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.DslDto;
using csharp.Features.FraudRules.ValidateDsl;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.FraudRules.ValidateDsl;

public static class ValidateDslEndpoint
{
    public static void ValidateDslMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/fraud-rules/validate", async (
                IMediator mediator,
                [FromBody] ValidateDslRequest bodyRequest,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var result = await mediator.Send(bodyRequest, cancellationToken);
                    return Results.Ok(result);
                }
                catch (UnauthorizedException ex)
                {
                    return Results.Json(
                        data: new ApiErrorDto(
                            code: "UNAUTHORIZED",
                            message: ex.Message,
                            traceId: ex.TraceId,
                            timestamp: ex.Timestamp,
                            path: ex.Path),
                        statusCode: StatusCodes.Status401Unauthorized
                    );
                }
                catch (ForbiddenException ex)
                {
                    return Results.Json(
                        data: new ApiErrorDto(
                            code: "FORBIDDEN",
                            message: ex.Message,
                            traceId: ex.TraceId,
                            timestamp: ex.Timestamp,
                            path: ex.Path),
                        statusCode: StatusCodes.Status403Forbidden
                    );
                }
                catch (BadRequestException ex)
                {
                    return Results.Json(
                        data: new ApiErrorDto(
                            code: "BAD_REQUEST",
                            message: ex.Message,
                            traceId: ex.TraceId,
                            timestamp: ex.Timestamp,
                            path: ex.Path),
                        statusCode: StatusCodes.Status400BadRequest
                    );
                }
                catch (Exception ex)
                {
                    var traceId = Guid.NewGuid().ToString();
                    var timestamp = DateTime.UtcNow;
                    var path = "/api/v1/fraud-rules/validate";


                    return Results.Json(
                        data: new ApiErrorDto(
                            code: "INTERNAL_SERVER_ERROR",
                            message: "Внутренняя ошибка сервера",
                            traceId: traceId,
                            timestamp: timestamp,
                            path: path,
                            details: new { error = ex.Message }
                        ),
                        statusCode: StatusCodes.Status500InternalServerError
                    );
                }
            })
            .RequireAuthorization()
            .WithName("ValidateDsl")
            .Produces<DslValidateResponseDto>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}