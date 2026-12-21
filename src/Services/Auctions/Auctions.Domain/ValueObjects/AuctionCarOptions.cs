namespace Auctions.Domain.ValueObjects;

public sealed record AuctionCarOptions
{
    public bool TowBar { get; init; }
    public bool RoofRails { get; init; }
    public bool SunRoof { get; init; }
    public bool PanoramicRoof { get; init; }
    public bool RainSensor { get; init; }
    public bool RearViewCamera { get; init; }
    public bool ParkingSensors { get; init; }
    public bool BlindSpotSensor { get; init; }
    public bool HeatedSeats { get; init; }
    public bool HeatedWindshield { get; init; }
    public bool HeatedMirrors { get; init; }
    public bool HeatedSteeringWheel { get; init; }
    public bool AutonomousHeater { get; init; }
    public bool ClimateControl { get; init; }
    public bool AirConditioner { get; init; }
    public bool CruiseControl { get; init; }
    public bool SteeringWheelMultimedia { get; init; }
    public bool ElectricSeats { get; init; }
    public bool FrontElectroWindows { get; init; }
    public bool RearElectroWindows { get; init; }
    public bool AirBags { get; init; }
    public bool IsTradable { get; init; }
    public bool IsRegistered { get; init; }
    public bool Abs { get; init; }
    public bool Esp { get; init; }
    public bool Asr { get; init; }
    public bool Immobilizer { get; init; }
    public bool Signaling { get; init; }
}
