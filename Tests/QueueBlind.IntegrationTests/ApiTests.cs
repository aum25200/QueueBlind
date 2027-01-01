using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace QueueBlind.IntegrationTests;
public class ApiFactAttribute : FactAttribute
{
    public ApiFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_URL")))
            Skip = "Set QUEUEBLIND_TEST_URL to a running seeded development API.";
    }
}
public class ApiTests
{
    private readonly HttpClient client = new() { BaseAddress = new Uri(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_URL") ?? "http://localhost:5000") };
    [ApiFact]
    public async Task DiscoveryAndAuthorization()
    {
        var discovery = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/locations");
        Assert.True(discovery.GetProperty("total").GetInt32() > 0);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/locations?sort=wait")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/locations?latitude=40.71&longitude=-74.01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/locations?latitude=91&longitude=0")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register", new { email = "bad", password = "x", name = "" })).StatusCode);
    }
    [ApiFact]
    public async Task VisitorCannotAdminister()
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "visitor@queueblind.local", password = "QueueBlindDemo!2027" });
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/profile")).StatusCode);
    }
}
