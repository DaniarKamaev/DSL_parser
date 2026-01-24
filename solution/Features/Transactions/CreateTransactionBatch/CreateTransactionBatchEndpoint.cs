using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.CreateTransactionBatch;

public static class CreateTransactionBatchEndpoint
{
    public static void CreateTransactionBatchMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/transactions/batch", async (
            IMediator mediator,
            HttpContext httpContext,
            [FromBody] TransactionBatchCreateRequestDto bodyRequest,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(new CreateTransactionBatchRequest
                {
                    Items = bodyRequest.Items
                }, cancellationToken);
                
                var allSuccess = result.Items.All(item => item.Error == null);
                var statusCode = allSuccess ? StatusCodes.Status201Created : StatusCodes.Status207MultiStatus;
                
                return Results.Json(result, statusCode: statusCode);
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
            catch (NotFoundException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: ex.Code,
                        Message: ex.Message,
                        TraceId: ex.TraceId,
                        Timestamp: ex.Timestamp,
                        Path: ex.Path,
                        Details: ex.Details),
                    statusCode: StatusCodes.Status404NotFound
                );
            }
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new ValidationErrorResponse
                    {
                        Code = "VALIDATION_FAILED",
                        Message = "Некоторые поля не прошли валидацию",
                        TraceId = Guid.NewGuid().ToString(),
                        Timestamp = DateTime.UtcNow,
                        Path = "/api/v1/transactions/batch",
                        FieldErrors = ex.Errors.Select(e => new ValidationFieldError
                        {
                            Field = e.Field,
                            Issue = e.Issue,
                            RejectedValue = e.RejectedValue
                        }).ToList()
                    },
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
        })
        .RequireAuthorization()
        .WithName("CreateTransactionBatch")
        .Produces<TransactionBatchResultDto>(StatusCodes.Status201Created)
        .Produces<TransactionBatchResultDto>(StatusCodes.Status207MultiStatus)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
        .Produces<ValidationErrorResponse>(StatusCodes.Status422UnprocessableEntity);
    }
}