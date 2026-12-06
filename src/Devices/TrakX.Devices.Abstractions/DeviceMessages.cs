namespace TrakX.Devices.Abstractions;

/// <summary>How a device identified itself. Never an IP address.</summary>
public enum DeviceIdKind
{
    Imei,
    TerminalPhone,
}

public readonly record struct DeviceIdentity(DeviceIdKind Kind, string Value);

/// <summary>
/// Protocol-neutral message produced by any protocol plugin. The platform only sees these types, so adding
/// a protocol never changes the Application or Domain layers.
/// </summary>
public abstract record DeviceMessage(DeviceIdentity? Device, DateTimeOffset ReceivedAtUtc);

public sealed record LoginMessage(DeviceIdentity? Device, DateTimeOffset ReceivedAtUtc, string? ModelCode = null)
    : DeviceMessage(Device, ReceivedAtUtc);

public sealed record HeartbeatMessage(
    DeviceIdentity? Device,
    DateTimeOffset ReceivedAtUtc,
    bool? Ignition = null,
    bool? Charging = null,
    bool? EngineCut = null,
    int? GsmLevel = null,
    double? ExternalVoltage = null)
    : DeviceMessage(Device, ReceivedAtUtc);

/// <summary>A GPS point. <see cref="IsHistorical"/> data (blind-area, re-upload) must never update the latest location.</summary>
public sealed record LocationMessage(
    DeviceIdentity? Device,
    DateTimeOffset ReceivedAtUtc,
    DateTimeOffset GpsTimeUtc,
    double Latitude,
    double Longitude,
    bool IsValidFix,
    bool IsHistorical,
    double? SpeedKmh = null,
    double? CourseDegrees = null,
    int? Satellites = null,
    double? MileageKm = null,
    bool? Ignition = null,
    int? PacketSerial = null)
    : DeviceMessage(Device, ReceivedAtUtc);

/// <summary>Alarm with a protocol-neutral code. Each plugin owns its own model-specific code table.</summary>
public sealed record AlarmMessage(
    DeviceIdentity? Device,
    DateTimeOffset ReceivedAtUtc,
    AlarmKind Kind,
    string RawCode,
    LocationMessage? Location = null)
    : DeviceMessage(Device, ReceivedAtUtc);

public sealed record CommandResponseMessage(
    DeviceIdentity? Device,
    DateTimeOffset ReceivedAtUtc,
    string CorrelationId,
    string Text)
    : DeviceMessage(Device, ReceivedAtUtc);

public enum AlarmKind
{
    Unknown,
    Sos,
    PowerCut,
    LowBattery,
    Vibration,
    Overspeed,
    GeofenceIn,
    GeofenceOut,
    Displacement,
    Tamper,
    Collision,
    HarshAcceleration,
    HarshBraking,
    HarshTurn,
    IgnitionOn,
    IgnitionOff,
}

/// <summary>A platform-initiated command. The plugin maps it to the model's own grammar (for example RELAY,1# or DYD,000000#).</summary>
public sealed record DeviceCommand(DeviceCommandKind Kind, string CorrelationId);

public enum DeviceCommandKind
{
    EngineCut,
    EngineRestore,
    QueryPosition,
    Reset,
}
