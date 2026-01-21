using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.FraudRuleDto;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.CreateFraudRule;

public static class CreateFraudRuleEndpoint
{
    public static void CreateFraudRuleMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/fraud-rules", async (
            IMediator mediator,
            [FromBody] FraudRuleCreateRequestDto bodyRequest,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(new CreateFraudRuleRequest
                {
                    Name = bodyRequest.Name,
                    Description = bodyRequest.Description,
                    DslExpression = bodyRequest.DslExpression,
                    Enabled = bodyRequest.Enabled,
                    Priority = bodyRequest.Priority
                }, cancellationToken);
                
                return Results.Created($"/api/v1/fraud-rules/{result.Id}", result);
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
                        Path: "/api/v1/fraud-rules"
                        //FieldErrors: ex.Errors
                    ),
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
        })
        .RequireAuthorization()
        .WithName("CreateFraudRule")
        .Produces<FraudRuleDto>(StatusCodes.Status201Created)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
        .Produces<ApiErrorResponse>(StatusCodes.Status422UnprocessableEntity);
    }
}