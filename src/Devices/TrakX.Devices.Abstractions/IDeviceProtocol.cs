using System.Buffers;

namespace TrakX.Devices.Abstractions;

/// <summary>
/// One GPS protocol family (for example GT06, JT/T 808, AIS-140). Implement this and register it
/// with DI (one <c>AddXxxProtocol()</c> extension per protocol library) to add support for a new device vendor or protocol version.
/// The Gateway never references a concrete protocol.
/// </summary>
public interface IDeviceProtocol
{
    /// <summary>Stable identifier, e.g. "gt06". Stored with the device so a model maps to its protocol.</summary>
    string Name { get; }

    /// <summary>Decides from the first bytes of a connection whether this protocol owns it.</summary>
    ProtocolMatch Probe(ReadOnlySpan<byte> firstBytes);

    /// <summary>Creates per-connection state (serial numbers, subpackage buffers, command correlation).</summary>
    IDeviceProtocolSession CreateSession();
}

public enum ProtocolMatch
{
    No,
    NeedMoreData,
    Yes,
}

/// <summary>Per-connection decoder and encoder. Not thread-safe; one instance per TCP connection.</summary>
public interface IDeviceProtocolSession
{
    /// <summary>
    /// Tries to decode one frame from <paramref name="buffer"/>. On success or on an invalid frame the buffer
    /// is advanced past the consumed bytes. Handles partial reads (NeedMoreData) and multiple frames per read
    /// (call repeatedly).
    /// </summary>
    DecodeStatus TryDecode(ref ReadOnlySequence<byte> buffer, out DecodedFrame? frame);

    /// <summary>Encodes a platform command for this device model, or null if the model does not support it.</summary>
    ReadOnlyMemory<byte>? EncodeCommand(DeviceCommand command);
}

public enum DecodeStatus
{
    NeedMoreData,
    Decoded,
    Invalid,
}

/// <summary>Result of decoding one frame: normalized messages plus any bytes that must be sent back (ACK).</summary>
public sealed record DecodedFrame(
    IReadOnlyList<DeviceMessage> Messages,
    ReadOnlyMemory<byte> Reply);
