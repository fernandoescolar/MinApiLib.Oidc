// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Features;

/// <summary>
/// A test server with the SCIM endpoints over in-memory providers, and an authenticated client. Each test gets its
/// own server and store.
/// </summary>
public abstract class ScimEndpointTest : IAsyncLifetime
{
    protected const string UserSchema = ScimConstants.Schemas.User;

    protected IHost Host { get; private set; } = default!;

    protected HttpClient Client { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        Host = await new HostBuilder()
            // As in Development: a scoped service resolved from the root provider fails.
            .UseDefaultServiceProvider(options => options.ValidateScopes = options.ValidateOnBuild = true)
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddSingleton<MemoryStore>();
                    services.AddScim(options => options.DocumentationUri = "https://example.com/scim")
                        .AddUserProvider<MemoryUsers>()
                        .AddGroupProvider<MemoryGroups>()
                        .AddAuthenticator<StaticToken>();
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapScim());
                }))
            .StartAsync();
        Client = Host.GetTestClient();
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", StaticToken.Token);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Host.StopAsync();
        Host.Dispose();
        GC.SuppressFinalize(this);
    }

    protected Task<HttpResponseMessage> GetAsync(string path)
        => Client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    protected Task<HttpResponseMessage> DeleteAsync(string path)
        => Client.DeleteAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string body, string mediaType = ScimConstants.MediaType)
        => Client.SendAsync(new HttpRequestMessage(method, new Uri(path, UriKind.Relative)) { Content = new StringContent(body, Encoding.UTF8, mediaType) }, TestContext.Current.CancellationToken);

    /// <summary>Gets a document that must be there.</summary>
    protected async Task<JsonElement> GetOkAsync(string path)
    {
        var response = await GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync(response);
    }

    /// <summary>Creates a resource and returns its id.</summary>
    protected async Task<string> CreateAsync(string endpoint, string json)
    {
        var response = await SendAsync(HttpMethod.Post, endpoint, json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadAsync(response)).GetProperty("id").GetString()!;
    }

    protected static Task<JsonElement> ReadAsync(HttpResponseMessage response)
        => response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    /// <summary>Checks that the response is a SCIM error with the status and, if given, the <c>scimType</c>.</summary>
    protected static async Task AssertScimErrorAsync(HttpResponseMessage response, HttpStatusCode status, string? scimType = null)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(ScimConstants.MediaType, response.Content.Headers.ContentType?.MediaType);
        var error = await ReadAsync(response);
        Assert.Equal(ScimConstants.Schemas.Error, error.GetProperty("schemas")[0].GetString());
        Assert.Equal(((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture), error.GetProperty("status").GetString());
        if (scimType != null)
        {
            Assert.Equal(scimType, error.GetProperty("scimType").GetString());
        }
    }

    private sealed class StaticToken : IScimAuthenticator
    {
        public const string Token = "secret";

        public Task<ClaimsPrincipal?> AuthenticateAsync(HttpContext http)
            => Task.FromResult(http.Request.Headers.Authorization.ToString() == "Bearer " + Token
                ? new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "scim")], "Test"))
                : null);
    }

    /// <summary>The resources of one test server, by resource type and id.</summary>
    private sealed class MemoryStore
    {
        private readonly Dictionary<string, Dictionary<string, JsonObject>> _stores = new(StringComparer.Ordinal);

        public Dictionary<string, JsonObject> For(string resourceType)
        {
            lock (_stores)
            {
                return _stores.TryGetValue(resourceType, out var store) ? store : _stores[resourceType] = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            }
        }
    }

    /// <summary>Resources in a dictionary, filtered with the in-memory evaluator, that keep one attribute unique.</summary>
    private abstract class MemoryProvider(MemoryStore stores, string resourceType, string endpoint, string uniqueAttribute) : IScimResourceProvider
    {
        private Dictionary<string, JsonObject> Store => stores.For(resourceType);

        public Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken cancellationToken)
        {
            var all = Store.Values.Where(r => query.Filter == null || ScimFilterEvaluator.Matches(query.Filter, r)).ToList();
            var page = all.Skip(query.Skip).Take(query.Count).Select(r => (JsonObject)r.DeepClone()).ToList();
            return Task.FromResult(new ScimPage(page, all.Count));
        }

        public Task<JsonObject?> GetAsync(ScimContext context, string id, ScimAttributeSelection attributes, CancellationToken cancellationToken)
            => Task.FromResult(Store.TryGetValue(id, out var r) ? (JsonObject)r.DeepClone() : null);

        public Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken cancellationToken)
            => Task.FromResult(Save(context, Guid.NewGuid().ToString("N"), resource, DateTime.UtcNow));

        public Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken cancellationToken)
        {
            if (!Store.TryGetValue(id, out var existing))
            {
                return Task.FromResult<JsonObject?>(null);
            }

            var created = DateTime.Parse(existing["meta"]!["created"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
            return Task.FromResult<JsonObject?>(Save(context, id, resource, created));
        }

        public Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken cancellationToken) => Task.FromResult(Store.Remove(id));

        private JsonObject Save(ScimContext context, string id, JsonObject resource, DateTime created)
        {
            var unique = resource.GetString(uniqueAttribute) ?? throw ScimException.InvalidValue($"{uniqueAttribute} is required.");
            if (Store.Values.Any(r => r["id"]!.GetValue<string>() != id && string.Equals(r.GetString(uniqueAttribute), unique, StringComparison.OrdinalIgnoreCase)))
            {
                throw ScimException.Conflict($"{uniqueAttribute} {unique} is taken.");
            }

            var stored = (JsonObject)resource.DeepClone();
            stored.Set("id", id);
            stored.Set("meta", ScimJson.Meta(resourceType, created, DateTime.UtcNow, context.Location(endpoint, id)));
            Store[id] = stored;
            return (JsonObject)stored.DeepClone();
        }
    }

    private sealed class MemoryUsers(MemoryStore stores) : MemoryProvider(stores, ScimConstants.UserResourceType, "/Users", "userName"), IScimUserProvider;

    private sealed class MemoryGroups(MemoryStore stores) : MemoryProvider(stores, ScimConstants.GroupResourceType, "/Groups", "displayName"), IScimGroupProvider;
}
