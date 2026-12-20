// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class SendUserPasswordResetTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_records_the_action()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/send-password-reset", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var events = await admin.GetJson($"/api/admin/users/{id}/events");
        Assert.Contains(events.EnumerateArray(), e => e.GetProperty("name").GetString()!.Contains("send-password-reset", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Returns_400_when_the_user_has_no_email()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"), withEmail: false);

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/send-password-reset", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("no e-mail", await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/users/missing/actions/send-password-reset", "{}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
