namespace AlbionPacketInspector.Models;

public sealed class PacketEntry
{
    public DateTime Time { get; init; }

    /// <summary>"EVT", "REQ", or "RSP"</summary>
    public string PacketType { get; init; } = "";

    public short Code { get; init; }
    public string Name { get; init; } = "";

    public Dictionary<byte, object> RawParameters { get; init; } = new();

    /// <summary>Pre-formatted parameter text for the detail panel.</summary>
    public string ParameterText { get; init; } = "";
}
