using Auctions.Application.Abstractions;
using Auctions.Application.DTOs;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.Questions;

public sealed record AskQuestionCommand(
    Guid LotId,
    Guid AuthorId,
    string QuestionText) : ICommand<LotQuestionDto>;

public sealed class AskQuestionCommandValidator : AbstractValidator<AskQuestionCommand>
{
    public AskQuestionCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.AuthorId).NotEmpty();
        RuleFor(x => x.QuestionText).NotEmpty().MinimumLength(5).MaximumLength(1000);
    }
}

public sealed class AskQuestionCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionReferenceRepository referenceRepository,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<AskQuestionCommand, LotQuestionDto>
{
    public async Task<Result<LotQuestionDto>> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        if (lot.Status is not (AuctionStatus.Scheduled or AuctionStatus.Active))
        {
            return AuctionErrors.InvalidStatusTransition(lot.Status.ToString(), "AskQuestion");
        }

        if (lot.SellerId == request.AuthorId)
        {
            return Error.Validation("Auctions.SellerCannotAsk", "Продавец не может задавать вопросы сам себе.");
        }

        var author = await referenceRepository.GetUserAsync(request.AuthorId, cancellationToken);
        if (author is null)
        {
            author = new UserReplica(request.AuthorId, "Участник", string.Empty, string.Empty);
            await referenceRepository.UpsertUserAsync(author, cancellationToken);
        }

        var nowUtc = DateTime.UtcNow;
        var question = lot.AddQuestion(request.AuthorId, request.QuestionText, nowUtc);
        await lotRepository.AddQuestionAsync(question, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new LotQuestionDto(
            question.Id,
            question.AuthorId,
            author?.ShortDisplayName ?? "Участник",
            question.QuestionText,
            question.AnswerText,
            question.CreatedAtUtc,
            question.AnsweredAtUtc);

        await realtimeNotifier.NotifyQuestionUpdatedAsync(lot.Id, dto, cancellationToken);
        return dto;
    }
}

public sealed record AnswerQuestionCommand(
    Guid LotId,
    Guid QuestionId,
    Guid SellerId,
    string AnswerText) : ICommand<LotQuestionDto>;

public sealed class AnswerQuestionCommandValidator : AbstractValidator<AnswerQuestionCommand>
{
    public AnswerQuestionCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.SellerId).NotEmpty();
        RuleFor(x => x.AnswerText).NotEmpty().MaximumLength(1500);
    }
}

public sealed class AnswerQuestionCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<AnswerQuestionCommand, LotQuestionDto>
{
    public async Task<Result<LotQuestionDto>> Handle(AnswerQuestionCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        if (lot.SellerId != request.SellerId)
        {
            return AuctionErrors.OnlySellerAllowed();
        }

        var question = lot.Questions.FirstOrDefault(q => q.Id == request.QuestionId);
        if (question is null)
        {
            return AuctionErrors.QuestionNotFound(request.QuestionId);
        }

        var answerResult = question.Answer(request.AnswerText, DateTime.UtcNow);
        if (answerResult.IsFailure)
        {
            return answerResult.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new LotQuestionDto(
            question.Id,
            question.AuthorId,
            question.Author?.ShortDisplayName ?? "Участник",
            question.QuestionText,
            question.AnswerText,
            question.CreatedAtUtc,
            question.AnsweredAtUtc);

        await realtimeNotifier.NotifyQuestionUpdatedAsync(lot.Id, dto, cancellationToken);
        return dto;
    }
}
