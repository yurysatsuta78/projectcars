namespace Listings.Domain.Enums;

public enum CarStatus
{
    Active = 0,
    Hidden = 1,
    Sold = 2
}

public enum CarSortBy
{
    Newest = 0,
    PriceAsc = 1,
    PriceDesc = 2,
    YearDesc = 3,
    MileageAsc = 4
}

public static class CarAllowedValues
{
    public static readonly IReadOnlySet<string> TransmissionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Автомат",
        "Механика"
    };

    public static readonly IReadOnlySet<string> BodyTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Внедорожник 3 дв.",
        "Внедорожник 5 дв.",
        "Кабриолет",
        "Купе",
        "Легковой фургон",
        "Лимузин",
        "Лифтбек",
        "Микроавтобус грузопассажирский",
        "Микроавтобус пассажирский",
        "Минивэн",
        "Пикап",
        "Родстер",
        "Седан",
        "Универсал",
        "Хэтчбек 3 дв.",
        "Хэтчбек 5 дв.",
        "Другой"
    };

    public static readonly IReadOnlySet<string> EngineTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Бензин",
        "Бензин(пропан-бутан)",
        "Бензин(метан)",
        "Бензин(гибрид)",
        "Дизель",
        "Дизель(гибрид)",
        "Электро"
    };

    public static readonly IReadOnlySet<string> DriveTrains = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Передний привод",
        "Задний привод",
        "Подключаемый полный привод",
        "Постоянный полный привод"
    };
}
