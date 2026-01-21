using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.UpdateFraudRule;

public static class UpdateFraudRuleEndpoint
{
    public static void UpdateFraudRuleMap(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/fraud-rules/{id}", async (
            Guid id,
            IMediator mediator,
            [FromBody] FraudRuleUpdateRequestDto bodyRequest,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(new UpdateFraudRuleRequest
                {
                    Id = id,
                    Name = bodyRequest.Name,
                    Description = bodyRequest.Description,
                    DslExpression = bodyRequest.DslExpression,
                    Enabled = bodyRequest.Enabled,
                    Priority = bodyRequest.Priority
                }, cancellationToken);
                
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
            catch (ConflictException ex)
            {
                return Results.Conflict(new ApiErrorResponse(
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
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "VALIDATION_FAILED",
                        Message: "Ошибка валидации полей",
                        TraceId: Guid.NewGuid().ToString(),
                        Timestamp: DateTime.UtcNow,
                        Path: $"/api/v1/fraud-rules/{id}"
                        //FieldErrors: ex.Errors
                    ),
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
        })
        .RequireAuthorization()
        .WithName("UpdateFraudRule")
        .Produces<FraudRuleDto>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
        .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
        .Produces<ApiErrorResponse>(StatusCodes.Status422UnprocessableEntity);
    }
}