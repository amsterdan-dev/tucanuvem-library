using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Shop.Api.Ordering;

namespace Shop.Tests;

public sealed class ShoppingSessionTests
{
    [Theory]
    [InlineData("Development", "http", false)]
    [InlineData("Development", "https", true)]
    [InlineData("Testing", "http", false)]
    [InlineData("Staging", "http", true)]
    [InlineData("Staging", "https", true)]
    [InlineData("Production", "https", true)]
    public void GuestCartUsesTheSessionTransportPolicy(string environment, string scheme, bool secure)
    {
        using var host = new HostBuilder().UseEnvironment(environment).Build();
        var context = new DefaultHttpContext { RequestServices = host.Services };
        context.Request.Scheme = scheme;
        _ = ShoppingSession.Owner(context, create: true);
        var cookie = Assert.Single(context.Response.GetTypedHeaders().SetCookie);
        Assert.Equal("shop.guest", cookie.Name.Value);
        Assert.True(cookie.HttpOnly);
        Assert.Equal(secure, cookie.Secure);
    }
}
