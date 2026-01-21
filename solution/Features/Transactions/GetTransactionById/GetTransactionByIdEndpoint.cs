using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO;
using csharp.Features.DTO.TransactionDto;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactionById;

public static class GetTransactionByIdEndpoint
{
    public static void GetTransactionByIdMap(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/transactions/{id}", async (
            Guid id,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await mediator.Send(new GetTransactionByIdRequest { Id = id }, cancellationToken);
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
        .WithName("GetTransactionById")
        .Produces<TransactionDecisionDto>(StatusCodes.Status200OK)
        .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
        .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
        .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);
    }
}