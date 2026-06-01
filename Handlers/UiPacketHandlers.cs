using AlbionPacketInspector.Models;
using LibAlbionProtocol.Models;
using LibNetWork.Interfaces;

namespace AlbionPacketInspector.Handlers;

public sealed class UiEventHandler : PacketHandler<EventPacket>
{
    private readonly Action<PacketEntry> _push;

    public UiEventHandler(Action<PacketEntry> push) => _push = push;

    protected override Task OnHandleAsync(EventPacket packet)
    {
        var name = Enum.IsDefined(typeof(EventCodes), (int)packet.EventCode)
            ? ((EventCodes)packet.EventCode).ToString()
            : "Unknown";

        _push(new PacketEntry
        {
            Time           = DateTime.Now,
            PacketType     = "EVT",
            Code           = packet.EventCode,
            Name           = name,
            RawParameters  = packet.Parameters,
            ParameterText  = PacketFormatHelper.Format(packet.Parameters)
        });

        return NextAsync(packet);
    }
}

public sealed class UiRequestHandler : PacketHandler<RequestPacket>
{
    private readonly Action<PacketEntry> _push;

    public UiRequestHandler(Action<PacketEntry> push) => _push = push;

    protected override Task OnHandleAsync(RequestPacket packet)
    {
        var name = Enum.IsDefined(typeof(OperationCodes), (int)packet.OperationCode)
            ? ((OperationCodes)packet.OperationCode).ToString()
            : "Unknown";

        _push(new PacketEntry
        {
            Time           = DateTime.Now,
            PacketType     = "REQ",
            Code           = packet.OperationCode,
            Name           = name,
            RawParameters  = packet.Parameters,
            ParameterText  = PacketFormatHelper.Format(packet.Parameters)
        });

        return NextAsync(packet);
    }
}

public sealed class UiResponseHandler : PacketHandler<ResponsePacket>
{
    private readonly Action<PacketEntry> _push;

    public UiResponseHandler(Action<PacketEntry> push) => _push = push;

    protected override Task OnHandleAsync(ResponsePacket packet)
    {
        var name = Enum.IsDefined(typeof(OperationCodes), (int)packet.OperationCode)
            ? ((OperationCodes)packet.OperationCode).ToString()
            : "Unknown";

        _push(new PacketEntry
        {
            Time           = DateTime.Now,
            PacketType     = "RSP",
            Code           = packet.OperationCode,
            Name           = name,
            RawParameters  = packet.Parameters,
            ParameterText  = PacketFormatHelper.Format(packet.Parameters)
        });

        return NextAsync(packet);
    }
}
