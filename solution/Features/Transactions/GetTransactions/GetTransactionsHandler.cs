using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.DTO.TransactionDto.Metadata;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactions;

public class GetTransactionsHandler : IRequestHandler<GetTransactionsRequest, PagedTransactionsDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetTransactionsHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<PagedTransactionsDto> Handle(GetTransactionsRequest request, CancellationToken cancellationToken)
    {
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        var validationErrors = new List<FieldError>();
        
        if (request.Page < 0)
        {
            validationErrors.Add(new FieldError
            {
                Field = "page",
                Issue = "must be >= 0",
                RejectedValue = request.Page
            });
        }
        
        if (request.Size < 1 || request.Size > 100)
        {
            validationErrors.Add(new FieldError
            {
                Field = "size",
                Issue = "must be between 1 and 100",
                RejectedValue = request.Size
            });
        }
        
        if (request.From.HasValue && request.To.HasValue && request.From >= request.To)
        {
            validationErrors.Add(new FieldError
            {
                Field = "from",
                Issue = "must be before 'to'",
                RejectedValue = request.From
            });
        }
        
        if (request.Status != null && request.Status != "APPROVED" && request.Status != "DECLINED")
        {
            validationErrors.Add(new FieldError
            {
                Field = "status",
                Issue = "must be 'APPROVED' or 'DECLINED'",
                RejectedValue = request.Status
            });
        }
        
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации параметров", validationErrors);
        }
        
        IQueryable<csharp.Models.Transaction> query = _db.Transactions;
        
        if (currentUserRole == "USER")
        {
            query = query.Where(t => t.UserId == currentUserId);
            
            if (request.UserId.HasValue && request.UserId.Value != currentUserId)
            {
                throw new ForbiddenException(
                    message: "Недостаточно прав",
                    code: "FORBIDDEN",
                    traceId: Guid.NewGuid().ToString(),
                    path: "/api/v1/transactions"
                );
            }
        }
        else if (currentUserRole == "ADMIN")
        {
            if (request.UserId.HasValue)
            {
                query = query.Where(t => t.UserId == request.UserId.Value);
            }
        }
        
        if (!string.IsNullOrEmpty(request.Status))
        {
            query = query.Where(t => t.Status == request.Status);
        }
        
        if (request.IsFraud.HasValue)
        {
            query = query.Where(t => t.IsFraud == request.IsFraud.Value);
        }
        
        if (request.From.HasValue)
        {
            query = query.Where(t => t.TransactionTimestamp >= request.From.Value);
        }
        
        if (request.To.HasValue)
        {
            query = query.Where(t => t.TransactionTimestamp < request.To.Value);
        }
        
        query = query.OrderByDescending(t => t.TransactionTimestamp);
        
        var totalCount = await query.CountAsync(cancellationToken);
        
        var transactions = await query
            .Skip(request.Page * request.Size)
            .Take(request.Size)
            .ToListAsync(cancellationToken);
        
        var transactionDtos = transactions.Select(MapToDto).ToList();
        
        return new PagedTransactionsDto
        {
            Items = transactionDtos,
            Total = totalCount,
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