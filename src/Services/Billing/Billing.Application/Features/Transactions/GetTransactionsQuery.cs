using Billing.Application.DTOs;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Billing.Application.Features.Transactions;

public sealed record GetTransactionsQuery(
    Guid UserId,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedTransactionsDto>;

public sealed class GetTransactionsQueryValidator : AbstractValidator<GetTransactionsQuery>
{
    public GetTransactionsQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetTransactionsQueryHandler(
    IReceiptStore receiptStore) : IQueryHandler<GetTransactionsQuery, PagedTransactionsDto>
{
    public async Task<Result<PagedTransactionsDto>> Handle(
        GetTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await receiptStore.GetByUserIdAsync(
            request.UserId,
            request.Page,
            request.PageSize,
            cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)request.PageSize);

        return new PagedTransactionsDto(
            items.Select(TransactionReceiptDto.FromEntity).ToList(),
            request.Page,
            request.PageSize,
            totalCount,
            totalPages);
    }
}
