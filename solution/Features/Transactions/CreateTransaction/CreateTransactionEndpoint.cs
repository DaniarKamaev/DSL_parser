using csharp.Exceptions;
using csharp.Features.DTO;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.FraudRules.CreateFraudRule;
using csharp.Features.Transactions.CreateTransaction;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace csharp.Features.Transactions.CreateTransaction;

public static class CreateTransactionEndpoint
{
    public static void CreateTransactionMap(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/transactions", async (
            IMediator mediator,
            [FromBody] CreateTransactionRequest bodyRequest,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(bodyRequest, cancellationToken);
                return Results.Created($"/api/v1/transactions/{result.Transaction.Id}", result);
            }
            catch (BadRequestException ex)
            {
                var details = new Details();
                return Results.BadRequest(new ApiErrorResponse(
                    Code: ex.Code,
                    Message: ex.Message,
                    TraceId: ex.TraceId,
                    Timestamp: ex.Timestamp,
                    Path: ex.Path,
                    Details: details
                ));
            }
            catch (NotFoundException ex)
            {
                return Results.NotFound(new ApiErrorResponse(
                    Code: ex.Code,
                    Message: ex.Message,
                    TraceId: ex.TraceId,
                    Timestamp: ex.Timestamp,
                    Path: ex.Path,
                    Details: ex.Details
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
                    statusCode: StatusCodes.Status401Unauthorized
                );
            }
            catch (ValidationException ex)
            {
                var validationError = new ValidationErrorResponse
                    {
                        Code = "VALIDATION_FAILED",
                        Message = "Ошибка валидации полей",
                        TraceId = Guid.NewGuid().ToString(),
                        Timestamp = DateTime.UtcNow,
                        Path = "/api/v1/transactions",
                        FieldErrors = ex.Errors?.Select(e => new ValidationFieldError
                        {
                            Field = e.Field,
                            Issue = e.Issue,
                            RejectedValue = e.RejectedValue
                        }).ToList() ?? new List<ValidationFieldError>()
                    };
                
                return Results.Json(
                    data: validationError,
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
            catch (Exception ex)
            {
                var traceId = Guid.NewGuid().ToString();
                var timestamp = DateTime.UtcNow;
                
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "INTERNAL_SERVER_ERROR",
                        Message: "Внутренняя ошибка сервера",
                        TraceId: traceId,
                        Timestamp: timestamp,
                        Path: "/api/v1/transactions"
                    ),
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        })
        .RequireAuthorization()
        .WithName("CreateTransaction")
        .Produces<TransactionDecisionDto>(StatusCodes.Status201Created)
        .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
        .Produces<ValidationErrorResponse>(StatusCodes.Status422UnprocessableEntity)
        .Produces<ApiErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}