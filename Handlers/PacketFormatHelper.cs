using System.Text;

namespace AlbionPacketInspector.Handlers;

internal static class PacketFormatHelper
{
    public static string Format(Dictionary<byte, object> parameters)
    {
        var sb = new StringBuilder();
        foreach (var kv in parameters.OrderBy(x => x.Key))
            sb.AppendLine($"  [{kv.Key,3}]  {FormatValue(kv.Value)}");
        return sb.ToString();
    }

    public static string FormatValue(object? v) => v switch
    {
        null       => "null",
        string s   => $"string  = \"{s}\"",
        bool b     => $"bool    = {b}",
        byte by    => $"byte    = {by}",
        short sh   => $"short   = {sh}",
        int i      => $"int     = {i}",
        long l     => $"long    = {l}",
        float f    => $"float   = {f:F4}",
        double d   => $"double  = {d:F4}",
        byte[] arr => $"byte[]  = [{string.Join(", ", arr.Take(20))}{(arr.Length > 20 ? $"  ...+{arr.Length - 20}" : "")}]",
        Array arr  => $"{arr.GetType().GetElementType()?.Name}[{arr.Length}]",
        _          => $"{v.GetType().Name} = {v}"
    };
}
