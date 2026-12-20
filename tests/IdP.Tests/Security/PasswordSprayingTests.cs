// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Trying one leaked password on each of many accounts, which the lockout of an account does not see.</summary>
public sealed class PasswordSprayingTests(IdPFixture fixture)
{
    private static Task<HttpResponseMessage> PostAsync(HttpClient browser, string path, string address)
    {
        // Behind a proxy, which says where the request comes from.
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent([]) };
        request.Headers.Add("X-Forwarded-For", address);
        return browser.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/login/mfa")]
    [InlineData("/register")]
    [InlineData("/forgot-password")]
    [InlineData("/reset-password")]
    public async Task One_address_cannot_go_on_for_ever(string path)
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:SignIn:RequestsPerMinute", "3"));
        using var browser = factory.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await PostAsync(browser, path, "203.0.113.7")).StatusCode);
        }

        var refused = await PostAsync(browser, path, "203.0.113.7");
        var another = await PostAsync(browser, path, "203.0.113.8");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, another.StatusCode);
    }

    [Fact]
    public async Task With_IPv6_the_network_of_a_customer_is_one_address()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:SignIn:RequestsPerMinute", "1"));
        using var browser = factory.CreateClient();
        await PostAsync(browser, "/login", "2001:db8:1:1::1");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostAsync(browser, "/login", "2001:db8:1:1:ffff::2")).StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await PostAsync(browser, "/login", "2001:db8:1:2::1")).StatusCode);
    }
}
