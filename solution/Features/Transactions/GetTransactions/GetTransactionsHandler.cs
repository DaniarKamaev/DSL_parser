using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.DTO.TransactionDto.Metadata;
using csharp.Features.FraudRules.CreateFraudRule;
using csharp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactions;

public class GetTransactionsHandler : IRequestHandler<GetTransactionsRequest, PagedTransactionsDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public async Task<PagedTransactionsDto> Handle(GetTransactionsRequest request, CancellationToken cancellationToken)
    {
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        var httpContext = _accessor.HttpContext;
        
        var path = httpContext?.Request.Path ?? string.Empty;
        var traceId = httpContext?.TraceIdentifier ?? Guid.NewGuid().ToString();
        
        if (request.Page < 0)
            throw new ValidationException("Некоторые поля не прошли валидацию", new List<FieldError>
            {
                new FieldError { Field = "page", Issue = "page must be >= 0", RejectedValue = request.Page }
            });
        
        if (request.Size < 1 || request.Size > 100)
            throw new ValidationException("Некоторые поля не прошли валидацию", new List<FieldError>
            {
                new FieldError { Field = "size", Issue = "size must be between 1 and 100", RejectedValue = request.Size }
            });
        
        IQueryable<Transaction> query = _db.Transactions;
        
        if (currentUserRole == "USER")
        {
            query = query.Where(t => t.UserId == currentUserId);
            
            if (request.UserId.HasValue && request.UserId.Value != currentUserId)
                throw new ForbiddenException(
                    message: "Недостаточно прав для выполнения операции",
                    code: "FORBIDDEN",
                    traceId: traceId,
                    path: path);
        }
        else if (currentUserRole == "ADMIN")
        {
            if (request.UserId.HasValue)
                query = query.Where(t => t.UserId == request.UserId.Value);
        }
        else
        {
            throw new UnauthorizedException(
                message: "Требуется аутентификация",
                code: "UNAUTHORIZED",
                traceId: traceId,
                path: path);
        }
        
        if (!string.IsNullOrEmpty(request.Status))
        {
            if (request.Status != "APPROVED" && request.Status != "DECLINED")
                throw new ValidationException("Некоторые поля не прошли валидацию", new List<FieldError>
                {
                    new FieldError { Field = "status", Issue = "status must be 'APPROVED' or 'DECLINED'", RejectedValue = request.Status }
                });
            
            query = query.Where(t => t.Status == request.Status);
        }
        
        if (request.IsFraud.HasValue)
            query = query.Where(t => t.IsFraud == request.IsFraud.Value);
        
        if (request.From.HasValue)
            query = query.Where(t => t.TransactionTimestamp >= request.From.Value);
        
        if (request.To.HasValue)
            query = query.Where(t => t.TransactionTimestamp < request.To.Value);
        
        query = query.OrderByDescending(t => t.TransactionTimestamp);
        
        var total = await query.CountAsync(cancellationToken);
        var transactions = await query
            .Skip(request.Page * request.Size)
            .Take(request.Size)
            .ToListAsync(cancellationToken);
        
        return new PagedTransactionsDto
        {
            Items = transactions.Select(MapToDto).ToList(),
            Total = total,
            Page = request.Page,
            Size = request.Size
        };
    }
    
    private TransactionDto MapToDto(csharp.Models.Transaction transaction)
    {
        TransactionMetadata? metadata = null;
    
        if (!string.IsNullOrEmpty(transaction.Metadata))
        {
            metadata = TransactionMetadata.FromJson(transaction.Metadata);
        }
    
        return new TransactionDto
        {
            Id = transaction.Id,
            UserId = transaction.UserId,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Status = transaction.Status,
            MerchantId = transaction.MerchantId,
            MerchantCategoryCode = transaction.MerchantCategoryCode,
            Timestamp = transaction.TransactionTimestamp,
            IpAddress = transaction.IpAddress,
            DeviceId = transaction.DeviceId,
            Channel = transaction.Channel,
            Location = transaction.Latitude.HasValue && transaction.Longitude.HasValue
                ? new TransactionLocationDto
                {
                    Country = transaction.Country,
                    City = transaction.City,
                    Latitude = transaction.Latitude,
                    Longitude = transaction.Longitude
                }
                : null,
            IsFraud = transaction.IsFraud,
            Metadata = metadata,
            CreatedAt = transaction.CreatedAt ?? DateTime.UtcNow
        };
    }
}