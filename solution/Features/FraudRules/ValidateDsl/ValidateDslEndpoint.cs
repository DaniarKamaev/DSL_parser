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
                        data: new ApiErrorDto
                        {
                            Code = "UNAUTHORIZED",
                            Message = ex.Message,
                            TraceId = ex.TraceId,
                            Timestamp = ex.Timestamp,
                            Path = ex.Path
                        },
                        statusCode: StatusCodes.Status401Unauthorized
                    );
                }
                catch (ForbiddenException ex)
                {
                    return Results.Json(
                        data: new ApiErrorDto
                        {
                            Code = "FORBIDDEN",
                            Message = ex.Message,
                            TraceId = ex.TraceId,
                            Timestamp = ex.Timestamp,
                            Path = ex.Path
                        },
                        statusCode: StatusCodes.Status403Forbidden
                    );
                }
                catch (Exception ex)
                {
                    var traceId = Guid.NewGuid().ToString();
                    var timestamp = DateTime.UtcNow;
                    var path = "/api/v1/fraud-rules/validate";

                    var logger = app.ServiceProvider.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "Необработанная ошибка при валидации DSL");

                    return Results.Json(
                        data: new ApiErrorDto
                        {
                            Code = "INTERNAL_SERVER_ERROR",
                            Message = "Внутренняя ошибка сервера",
                            TraceId = traceId,
                            Timestamp = timestamp,
                            Path = path
                        },
                        statusCode: StatusCodes.Status500InternalServerError
                    );
                }
            })
            .RequireAuthorization()
            .WithName("ValidateDsl")
            .WithTags("Fraud Rules");
    }
}