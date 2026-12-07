using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Viperball.DataServices.Services;
using Xunit;

namespace Viperball.DataServices.Tests;

public sealed class ApiIntegrationTests
{
    [Fact]
    public async Task RealExportFlowsThroughHttpIngestionAndResearchEndpoints()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Persistence:Provider", "InMemory");
            builder.UseSetting("SeedData:LoadSample", "false");
            builder.UseSetting("AzureAd:Enabled", "false");
        });
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ingestion/games")
        {
            Content = new StringContent(TestData.SampleJson(), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Season", "2026");
        request.Headers.Add("X-Source-Key", "api-test:creighton-at-marquette");
        request.Headers.Add("X-File-Name", "creighton-at-marquette.json");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<IngestGameResult>();
        Assert.NotNull(result);
        var games = await client.GetFromJsonAsync<List<Dictionary<string, object>>>("/api/games");
        Assert.Single(games!);
        var research = await client.GetStringAsync("/api/research/team-summary?certifiedOnly=false");
        Assert.Contains("Creighton University", research);
        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }
}
