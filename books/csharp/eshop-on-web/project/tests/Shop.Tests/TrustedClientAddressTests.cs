using System.Net;
using Microsoft.AspNetCore.Http;
using Shop.Api;

namespace Shop.Tests;

public sealed class TrustedClientAddressTests
{
    [Fact]
    public void DistinctClientsBehindTheTrustedProxyGetDistinctPartitions()
    {
        var proxy = IPAddress.Parse("172.20.0.3");
        IPAddress[] trusted = [proxy];
        var first = TrustedClientAddress.Select(proxy, "192.0.2.10", trusted);
        var second = TrustedClientAddress.Select(proxy.MapToIPv6(), "192.0.2.11", trusted);
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = first;
        var firstPartition = TrustedClientAddress.Partition(context);
        context.Connection.RemoteIpAddress = second;
        Assert.NotEqual(firstPartition, TrustedClientAddress.Partition(context));
        context.Connection.RemoteIpAddress = first.MapToIPv6();
        Assert.Equal(firstPartition, TrustedClientAddress.Partition(context));
    }

    [Fact]
    public void PreservesThePeerForAnUntrustedSocketOrInvalidForwardedAddress()
    {
        var peer = IPAddress.Parse("192.0.2.10");
        var proxy = IPAddress.Parse("172.20.0.3");
        Assert.Equal(peer, TrustedClientAddress.Select(peer, "192.0.2.11", [proxy]));
        Assert.Equal(proxy, TrustedClientAddress.Select(proxy, "192.0.2.10, 192.0.2.11", [proxy]));
    }
}
