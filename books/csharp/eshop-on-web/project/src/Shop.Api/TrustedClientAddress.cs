using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Primitives;

namespace Shop.Api;

internal sealed class TrustedClientAddress(RequestDelegate next, IConfiguration configuration)
{
    private const string Header = "X-EShop-Client-Address";
    private readonly string? proxy = configuration["Shop:TrustedClientProxy"];

    public async Task InvokeAsync(HttpContext context)
    {
        var peer = context.Connection.RemoteIpAddress;
        if (peer is not null && proxy is not null && context.Request.Headers.TryGetValue(Header, out var forwarded))
        {
            try
            {
                var trusted = await Dns.GetHostAddressesAsync(proxy, context.RequestAborted);
                context.Connection.RemoteIpAddress = Select(peer, forwarded, trusted);
            }
            catch (SocketException)
            {
                // When the proxy address cannot be verified, keep the connection address.
            }
        }
        context.Request.Headers.Remove(Header);
        await next(context);
    }

    internal static IPAddress Select(IPAddress peer, StringValues header, IPAddress[] trusted) =>
        header.Count == 1 && IPAddress.TryParse(header[0], out var client)
        && trusted.Any(address => address.MapToIPv6().Equals(peer.MapToIPv6()))
            ? client : peer;

    internal static string Partition(HttpContext context) =>
        context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "local";
}
