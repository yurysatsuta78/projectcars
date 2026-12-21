using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.ValueObjects;
using BuildingBlocks.Application.Storage;

namespace Auctions.Application.DTOs;

public sealed record AuctionLotImageDto(
    Guid Id,
    string Url,
    int SortOrder,
    bool IsMain);

public sealed record BidDto(
    Guid Id,
    Guid BidderId,
    string BidderShortName,
    decimal Amount,
    string Status,
    string? RejectionReason,
    DateTime CreatedAtUtc);

public sealed record LotQuestionDto(
    Guid Id,
    Guid AuthorId,
    string AuthorShortName,
    string QuestionText,
    string? AnswerText,
    DateTime CreatedAtUtc,
    DateTime? AnsweredAtUtc);

public sealed record AuctionDisputeDto(
    Guid Id,
    Guid OpenedByUserId,
    string OpenedByShortName,
    string Reason,
    IReadOnlyList<string> EvidenceImageUrls,
    string? CounterpartyResponse,
    IReadOnlyList<string> CounterpartyEvidenceImageUrls,
    DateTime? CounterpartyRespondedAtUtc,
    string Status,
    string? Resolution,
    string? ResolutionComment,
    int? BanDays,
    DateTime CreatedAtUtc,
    DateTime? ResolvedAtUtc);

public sealed record ContactInfoDto(
    Guid UserId,
    string FullName,
    string PhoneNumber);

public sealed record AuctionLotSummaryDto(
    Guid Id,
    string Title,
    string BrandName,
    string ModelName,
    string GenerationName,
    string CityName,
    string RegionName,
    int ProdYear,
    int Mileage,
    string? MainImageUrl,
    decimal StartPrice,
    decimal CurrentPrice,
    decimal BidStep,
    decimal DepositAmount,
    bool HasReserve,
    bool IsReserveMet,
    int BidCount,
    string Status,
    bool HasVin,
    bool IsVinVerified,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    DateTime CreatedAtUtc,
    Guid SellerId,
    string SellerShortName,
    Guid? CurrentWinnerId,
    string? CurrentWinnerShortName);

public sealed record AuctionLotDetailDto(
    Guid Id,
    string Title,
    Guid GenerationId,
    string BrandName,
    string ModelName,
    string GenerationName,
    Guid CityId,
    string CityName,
    string RegionName,
    int ProdYear,
    int Mileage,
    double EngineVolume,
    int EnginePower,
    string EngineType,
    string TransmissionType,
    string DriveTrain,
    string BodyType,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string CarState,
    string RegistrationCountry,
    string Description,
    AuctionCarOptions Options,
    string? Vin,
    string? VinPlateImageUrl,
    bool IsVinVerified,
    DateTime? ModeratedAtUtc,
    string? ModerationComment,
    decimal StartPrice,
    decimal BidStep,
    decimal? ReservePrice,
    bool HasReserve,
    bool IsReserveMet,
    decimal DepositAmount,
    decimal CurrentPrice,
    decimal MinimumNextBid,
    int BidCount,
    int DurationHours,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    DateTime? ReserveDecisionDeadlineUtc,
    DateTime? ConfirmationDeadlineUtc,
    string? DealConfirmationCode,
    DateTime? SellerConfirmedAtUtc,
    DateTime? BuyerConfirmedAtUtc,
    string Status,
    DateTime CreatedAtUtc,
    Guid SellerId,
    string SellerShortName,
    Guid? CurrentWinnerId,
    string? CurrentWinnerShortName,
    bool IsCurrentUserSeller,
    bool IsCurrentUserWinner,
    bool HasActiveDeposit,
    ContactInfoDto? SellerContact,
    ContactInfoDto? WinnerContact,
    IReadOnlyList<AuctionLotImageDto> Images,
    IReadOnlyList<BidDto> Bids,
    IReadOnlyList<LotQuestionDto> Questions,
    AuctionDisputeDto? ActiveOrLatestDispute);

public sealed record PlaceBidResponseDto(
    Guid BidId,
    string Status,
    decimal Amount,
    decimal CurrentPrice,
    int BidCount,
    DateTime EndsAtUtc,
    bool AntiSnipingTriggered,
    string? Message);

public sealed record BannedUserDto(
    Guid UserId,
    string FullName,
    string PhoneNumber,
    DateTime BannedUntilUtc,
    string? BanReason);

public static class AuctionDtoMapper
{
    public static AuctionLotSummaryDto ToSummary(AuctionLot lot, IFileUrlResolver urlResolver)
    {
        var mainImage = lot.Images
            .OrderByDescending(i => i.IsMain)
            .ThenBy(i => i.SortOrder)
            .FirstOrDefault();

        return new AuctionLotSummaryDto(
            Id: lot.Id,
            Title: lot.Generation?.FullTitle ?? "Автомобиль",
            BrandName: lot.Generation?.BrandName ?? string.Empty,
            ModelName: lot.Generation?.ModelName ?? string.Empty,
            GenerationName: lot.Generation?.GenerationName ?? string.Empty,
            CityName: lot.City?.CityName ?? string.Empty,
            RegionName: lot.City?.RegionName ?? string.Empty,
            ProdYear: lot.ProdYear,
            Mileage: lot.Mileage,
            MainImageUrl: urlResolver.Resolve(mainImage?.ImageUrl),
            StartPrice: lot.StartPrice,
            CurrentPrice: lot.CurrentPrice,
            BidStep: lot.BidStep,
            DepositAmount: lot.DepositAmount,
            HasReserve: lot.ReservePrice.HasValue,
            IsReserveMet: lot.IsReserveMet,
            BidCount: lot.BidCount,
            Status: lot.Status.ToString(),
            HasVin: !string.IsNullOrWhiteSpace(lot.Vin),
            IsVinVerified: lot.IsVinVerified,
            StartsAtUtc: lot.StartsAtUtc,
            EndsAtUtc: lot.EndsAtUtc,
            CreatedAtUtc: lot.CreatedAtUtc,
            SellerId: lot.SellerId,
            SellerShortName: lot.Seller?.ShortDisplayName ?? "Продавец",
            CurrentWinnerId: lot.CurrentWinnerId,
            CurrentWinnerShortName: lot.CurrentWinner?.ShortDisplayName);
    }

    public static AuctionLotDetailDto ToDetail(
        AuctionLot lot,
        Guid? viewerUserId,
        bool isAdmin,
        bool hasActiveDeposit,
        IFileUrlResolver urlResolver)
    {
        var isSeller = viewerUserId.HasValue && viewerUserId.Value == lot.SellerId;
        var isWinner = viewerUserId.HasValue && lot.CurrentWinnerId.HasValue && viewerUserId.Value == lot.CurrentWinnerId.Value;

        var contactsUnlocked = lot.Status is AuctionStatus.PendingConfirmation
            or AuctionStatus.Completed
            or AuctionStatus.Disputed;

        var canSeeContacts = isAdmin || (contactsUnlocked && (isSeller || isWinner));
        var canSeeVinPlate = isAdmin || isSeller;
        var canSeeReserveAmount = isAdmin || isSeller;
        var canSeeDealCode = lot.Status == AuctionStatus.PendingConfirmation && (isWinner || isAdmin);

        ContactInfoDto? sellerContact = canSeeContacts && lot.Seller is not null
            ? new ContactInfoDto(lot.Seller.Id, lot.Seller.FullName, lot.Seller.PhoneNumber)
            : null;

        ContactInfoDto? winnerContact = canSeeContacts && lot.CurrentWinner is not null
            ? new ContactInfoDto(lot.CurrentWinner.Id, lot.CurrentWinner.FullName, lot.CurrentWinner.PhoneNumber)
            : null;

        var latestDispute = lot.Disputes
            .OrderByDescending(d => d.CreatedAtUtc)
            .FirstOrDefault();

        AuctionDisputeDto? disputeDto = null;
        if (latestDispute is not null && (isAdmin || isSeller || isWinner))
        {
            var openerName = latestDispute.OpenedByUserId == lot.SellerId
                ? (lot.Seller?.ShortDisplayName ?? "Продавец")
                : (lot.CurrentWinner?.ShortDisplayName ?? "Победитель");

            disputeDto = new AuctionDisputeDto(
                latestDispute.Id,
                latestDispute.OpenedByUserId,
                openerName,
                latestDispute.Reason,
                latestDispute.EvidenceImageUrls.Select(u => urlResolver.Resolve(u) ?? u).ToList(),
                latestDispute.CounterpartyResponse,
                latestDispute.CounterpartyEvidenceImageUrls.Select(u => urlResolver.Resolve(u) ?? u).ToList(),
                latestDispute.CounterpartyRespondedAtUtc,
                latestDispute.Status.ToString(),
                latestDispute.Resolution?.ToString(),
                latestDispute.ResolutionComment,
                latestDispute.BanDays,
                latestDispute.CreatedAtUtc,
                latestDispute.ResolvedAtUtc);
        }

        var visibleBids = lot.Bids
            .Where(b => b.Status == BidStatus.Accepted || (viewerUserId.HasValue && b.BidderId == viewerUserId.Value) || isAdmin)
            .OrderByDescending(b => b.CreatedAtUtc)
            .Take(50)
            .Select(b => new BidDto(
                b.Id,
                b.BidderId,
                b.Bidder?.ShortDisplayName ?? "Участник",
                b.Amount,
                b.Status.ToString(),
                b.RejectionReason,
                b.CreatedAtUtc))
            .ToList();

        var questions = lot.Questions
            .OrderByDescending(q => q.CreatedAtUtc)
            .Select(q => new LotQuestionDto(
                q.Id,
                q.AuthorId,
                q.Author?.ShortDisplayName ?? "Участник",
                q.QuestionText,
                q.AnswerText,
                q.CreatedAtUtc,
                q.AnsweredAtUtc))
            .ToList();

        var images = lot.Images
            .OrderByDescending(i => i.IsMain)
            .ThenBy(i => i.SortOrder)
            .Select(i => new AuctionLotImageDto(
                i.Id,
                urlResolver.Resolve(i.ImageUrl) ?? i.ImageUrl,
                i.SortOrder,
                i.IsMain))
            .ToList();

        return new AuctionLotDetailDto(
            Id: lot.Id,
            Title: lot.Generation?.FullTitle ?? "Автомобиль",
            GenerationId: lot.GenerationId,
            BrandName: lot.Generation?.BrandName ?? string.Empty,
            ModelName: lot.Generation?.ModelName ?? string.Empty,
            GenerationName: lot.Generation?.GenerationName ?? string.Empty,
            CityId: lot.CityId,
            CityName: lot.City?.CityName ?? string.Empty,
            RegionName: lot.City?.RegionName ?? string.Empty,
            ProdYear: lot.ProdYear,
            Mileage: lot.Mileage,
            EngineVolume: lot.EngineVolume,
            EnginePower: lot.EnginePower,
            EngineType: lot.EngineType,
            TransmissionType: lot.TransmissionType,
            DriveTrain: lot.DriveTrain,
            BodyType: lot.BodyType,
            Color: lot.Color,
            InteriorColor: lot.InteriorColor,
            InteriorMaterial: lot.InteriorMaterial,
            CarState: lot.CarState,
            RegistrationCountry: lot.RegistrationCountry,
            Description: lot.Description,
            Options: lot.Options,
            Vin: lot.Vin,
            VinPlateImageUrl: canSeeVinPlate ? urlResolver.Resolve(lot.VinPlateImageUrl) : null,
            IsVinVerified: lot.IsVinVerified,
            ModeratedAtUtc: lot.ModeratedAtUtc,
            ModerationComment: lot.ModerationComment,
            StartPrice: lot.StartPrice,
            BidStep: lot.BidStep,
            ReservePrice: canSeeReserveAmount ? lot.ReservePrice : null,
            HasReserve: lot.ReservePrice.HasValue,
            IsReserveMet: lot.IsReserveMet,
            DepositAmount: lot.DepositAmount,
            CurrentPrice: lot.CurrentPrice,
            MinimumNextBid: lot.GetMinimumNextBid(),
            BidCount: lot.BidCount,
            DurationHours: lot.DurationHours,
            StartsAtUtc: lot.StartsAtUtc,
            EndsAtUtc: lot.EndsAtUtc,
            ReserveDecisionDeadlineUtc: lot.ReserveDecisionDeadlineUtc,
            ConfirmationDeadlineUtc: lot.ConfirmationDeadlineUtc,
            DealConfirmationCode: canSeeDealCode ? lot.DealConfirmationCode : null,
            SellerConfirmedAtUtc: lot.SellerConfirmedAtUtc,
            BuyerConfirmedAtUtc: lot.BuyerConfirmedAtUtc,
            Status: lot.Status.ToString(),
            CreatedAtUtc: lot.CreatedAtUtc,
            SellerId: lot.SellerId,
            SellerShortName: lot.Seller?.ShortDisplayName ?? "Продавец",
            CurrentWinnerId: lot.CurrentWinnerId,
            CurrentWinnerShortName: lot.CurrentWinner?.ShortDisplayName,
            IsCurrentUserSeller: isSeller,
            IsCurrentUserWinner: isWinner,
            HasActiveDeposit: hasActiveDeposit,
            SellerContact: sellerContact,
            WinnerContact: winnerContact,
            Images: images,
            Bids: visibleBids,
            Questions: questions,
            ActiveOrLatestDispute: disputeDto);
    }
}
