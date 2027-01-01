using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;
using Xunit;

namespace QueueBlind.IntegrationTests;
public class DatabaseFactAttribute : FactAttribute
{
    public DatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_URL")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_DB")))
            Skip = "Set QUEUEBLIND_TEST_URL and QUEUEBLIND_TEST_DB to a seeded, disposable development database.";
    }
}
public class WorkflowTests
{
    private static async Task<string> Login(HttpClient http, string role)
    {
        var r = await http.PostAsJsonAsync("api/auth/login", new { email = role + "@queueblind.local", password = "QueueBlindDemo!2027" });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }
    [DatabaseFact]
    public async Task TenantIsolationAndPersistence()
    {
        using var http = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_URL")! + "/") };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "admin"));
        var opts = new DbContextOptionsBuilder<QueueDb>().UseNpgsql(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_DB")).Options;
        await using var db = new QueueDb(opts);
        var org = new Organization { Name = "Isolated test " + Guid.NewGuid() };
        var location = new Location { OrganizationId = org.Id, Name = "Other tenant", Address = "Test", Category = "Other" };
        var area = new ServiceArea { LocationId = location.Id, Name = "Other area" };
        db.AddRange(org, location, area);
        await db.SaveChangesAsync();
        try
        {
            var denied = await http.PutAsJsonAsync("api/admin/locations/" + location.Id,
                new { name = "Changed", address = "Test", category = "Other", latitude = 0, longitude = 0 });
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsJsonAsync("api/locations/areas/" + area.Id + "/staff", new { count = 5 })).StatusCode);
            var created = await http.PostAsJsonAsync("api/admin/locations",
                new { name = "Test " + Guid.NewGuid(), address = "Test address", category = "Other", latitude = 0, longitude = 0 });
            created.EnsureSuccessStatusCode();
            var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            Assert.True(await db.Locations.AnyAsync(x => x.Id == id));
            Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync("api/admin/locations/" + id)).StatusCode);
        }
        finally
        {
            db.Remove(area); db.Remove(location); db.Remove(org);
            await db.SaveChangesAsync();
        }
    }
    [DatabaseFact]
    public async Task CameraAndVisitorReportsReachQueueEngine()
    {
        using var http = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("QUEUEBLIND_TEST_URL")! + "/") };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "admin"));
        async Task<Guid> Create(string path, object body)
        {
            var r = await http.PostAsJsonAsync(path, body); r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }
        var location = await Create("api/admin/locations", new { name = "Workflow " + Guid.NewGuid(), address = "Test", category = "Other", latitude = 0, longitude = 0 });
        try
        {
            var area = await Create($"api/admin/locations/{location}/areas", new { name = "Service", averageServiceMinutes = 4 });
            await Create($"api/admin/areas/{area}/counters", new { name = "One", active = true });
            var camera = await http.PostAsJsonAsync($"api/admin/areas/{area}/cameras", new { name = "Test camera" });
            camera.EnsureSuccessStatusCode();
            var device = await camera.Content.ReadFromJsonAsync<JsonElement>();
            var url = $"api/camera/{device.GetProperty("id").GetGuid()}/observations";
            Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsJsonAsync(url, new { count = 8, quality = 1, observedAt = DateTimeOffset.UtcNow })).StatusCode);
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("X-Device-Key", device.GetProperty("key").GetString());
            request.Content = JsonContent.Create(new { count = 8, quality = 1, observedAt = DateTimeOffset.UtcNow });
            var result = await http.SendAsync(request); result.EnsureSuccessStatusCode();
            var estimate = await result.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(8, estimate.GetProperty("count").GetDouble());
            Assert.Equal(32, estimate.GetProperty("minutes").GetDouble());
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "visitor"));
            var report = await http.PostAsJsonAsync($"api/locations/areas/{area}/reports", new { count = 7, waitMinutes = 25 });
            report.EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.TooManyRequests, (await http.PostAsJsonAsync($"api/locations/areas/{area}/reports", new { count = 7 })).StatusCode);
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "admin"));
            var visitorOnly = await Create($"api/admin/locations/{location}/areas", new { name = "Visitor only", averageServiceMinutes = 3 });
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "visitor"));
            (await http.PostAsJsonAsync($"api/locations/areas/{visitorOnly}/reports", new { count = 4 })).EnsureSuccessStatusCode();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "admin"));
            var reports = await http.GetFromJsonAsync<JsonElement[]>("api/admin/reports");
            var reportId = reports!.Single(r => r.GetProperty("serviceAreaId").GetGuid() == visitorOnly).GetProperty("id").GetGuid();
            (await http.PutAsJsonAsync($"api/admin/reports/{reportId}", "Rejected")).EnsureSuccessStatusCode();
            var status = await http.GetFromJsonAsync<JsonElement>($"api/areas/{visitorOnly}/status");
            Assert.Equal("Unknown", status.GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, status.GetProperty("count").ValueKind);
        }
        finally
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(http, "admin"));
            await http.DeleteAsync("api/admin/locations/" + location);
        }
    }
}
