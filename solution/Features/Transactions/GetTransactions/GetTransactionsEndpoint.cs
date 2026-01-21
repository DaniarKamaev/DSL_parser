using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactions;

public static class GetTransactionsEndpoint
{
    public static void GetTransactionsMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/transactions", async (
            [FromQuery] Guid? userId,
            [FromQuery] string? status,
            [FromQuery] bool? isFraud,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int? page,
            [FromQuery] int? size,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var request = new GetTransactionsRequest
                {
                    UserId = userId,
                    Status = status,
                    IsFraud = isFraud,
                    From = from,
                    To = to,
                    Page = page ?? 0,
                    Size = Math.Min(size ?? 20, 100)
                };
                
                var result = await mediator.Send(request, cancellationToken);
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
            catch (ValidationException ex)
            {
                return Results.Json(
                    data: new ApiErrorResponse(
                        Code: "VALIDATION_FAILED",
                        Message: "Ошибка валидации параметров",
                        TraceId: Guid.NewGuid().ToString(),
                        Timestamp: DateTime.UtcNow,
                        Path: "/api/v1/transactions"
                        //FieldErrors: ex.Errors
                    ),
                    statusCode: StatusCodes.Status422UnprocessableEntity
                );
            }
        })
        .RequireAuthorization()
        .WithName("GetTransactions")
        .Produces<PagedTransactionsDto>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status422UnprocessableEntity);
    }
}