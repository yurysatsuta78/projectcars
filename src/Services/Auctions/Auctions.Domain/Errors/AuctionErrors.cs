using BuildingBlocks.Domain;

namespace Auctions.Domain.Errors;

public static class AuctionErrors
{
    public static Error LotNotFound(Guid lotId) =>
        Error.NotFound("Auctions.LotNotFound", $"Аукционный лот '{lotId}' не найден.");

    public static Error InvalidStatusTransition(string currentStatus, string action) =>
        Error.Conflict("Auctions.InvalidStatus", $"Действие '{action}' недоступно для лота в статусе '{currentStatus}'.");

    public static Error SellerCannotBid() =>
        Error.Forbidden("Auctions.SellerCannotBid", "Продавец не может делать ставки на собственный лот.");

    public static Error UserAuctionBanned(DateTime bannedUntilUtc) =>
        Error.Forbidden(
            "Auctions.UserBanned",
            $"Участие в аукционах заблокировано до {bannedUntilUtc:dd.MM.yyyy HH:mm} UTC.");

    public static Error AuctionNotActive() =>
        Error.Conflict("Auctions.NotActive", "Торги по данному лоту сейчас не активны.");

    public static Error AuctionAlreadyEnded() =>
        Error.Conflict("Auctions.AlreadyEnded", "Время торгов по данному лоту уже истекло.");

    public static Error BidTooLow(decimal minimumRequired) =>
        Error.Validation("Auctions.BidTooLow", $"Минимальная следующая ставка: ${minimumRequired:N0}.");

    public static Error InvalidVin() =>
        Error.Validation("Auctions.InvalidVin", "VIN должен состоять из 17 латинских символов и цифр (без I, O, Q).");

    public static Error NotLotParticipant() =>
        Error.Forbidden("Auctions.NotParticipant", "Действие доступно только продавцу или победителю аукциона.");

    public static Error OnlySellerAllowed() =>
        Error.Forbidden("Auctions.OnlySeller", "Действие доступно только продавцу лота.");

    public static Error InvalidDealCode() =>
        Error.Validation("Auctions.InvalidDealCode", "Неверный 6-значный код подтверждения сделки.");

    public static Error DisputeAlreadyOpen() =>
        Error.Conflict("Auctions.DisputeAlreadyOpen", "По данному лоту уже открыт спор.");

    public static Error DisputeNotFound() =>
        Error.NotFound("Auctions.DisputeNotFound", "Активный спор по данному лоту не найден.");

    public static Error QuestionNotFound(Guid questionId) =>
        Error.NotFound("Auctions.QuestionNotFound", $"Вопрос '{questionId}' не найден.");

    public static Error LockUnavailable() =>
        Error.Conflict("Auctions.LockUnavailable", "Лот сейчас обрабатывает другую ставку. Повторите попытку через секунду.");

    public static Error ReferenceNotFound(string entity, Guid id) =>
        Error.NotFound("Auctions.ReferenceNotFound", $"{entity} '{id}' не найден.");

    public static Error UserNotFound(Guid userId) =>
        Error.NotFound("Auctions.UserNotFound", $"Пользователь '{userId}' не найден.");
}
