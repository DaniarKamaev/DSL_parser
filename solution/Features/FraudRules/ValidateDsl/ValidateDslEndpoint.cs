using csharp.Exceptions;
using csharp.Features.DTO;
using csharp.Features.DTO.DslDto;
using csharp.Features.FraudRules.CreateFraudRule;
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
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "VALIDATION_FAILED",
                        Message: "Ошибка валидации полей",
                        TraceId: Guid.NewGuid().ToString(),
                        Timestamp: DateTime.UtcNow,
                        Path: "/api/v1/fraud-rules/validate"
                        //FieldErrors: ex.Errors
                    ),
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
            catch (BadRequestException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path),
                    statusCode: StatusCodes.Status400BadRequest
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
                        Path: "/api/v1/fraud-rules/validate"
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
        .Produces<ApiErrorResponse>(StatusCodes.Status422UnprocessableEntity)
        .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}