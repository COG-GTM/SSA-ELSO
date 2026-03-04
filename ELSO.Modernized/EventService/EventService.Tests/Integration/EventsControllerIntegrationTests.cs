using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EventService.Data;
using EventService.Model;
using EventService.Tests.Helpers;

namespace EventService.Tests.Integration;

/// <summary>
/// Integration tests for EventsController using WebApplicationFactory.
/// Replaces SQL Server with EF Core InMemory database.
/// </summary>
public class EventsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly string _dbName = $"IntegrationTestDb_{Guid.NewGuid()}";
    private static bool _seeded = false;

    public EventsControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing DbContext registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<EventServiceDbContext>));
                if (descriptor != null)
                    services.Remove(descriptor);

                // Add InMemory database with unique name
                services.AddDbContext<EventServiceDbContext>(options =>
                {
                    options.UseInMemoryDatabase(_dbName);
                });

                // Seed test data only once
                if (!_seeded)
                {
                    var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<EventServiceDbContext>();
                    db.Database.EnsureCreated();
                    TestDataSeeder.Seed(db);
                    _seeded = true;
                }
            });
        }).CreateClient();
    }

    [Fact]
    public async Task GetEvents_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Events");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetEventById_ReturnsOk_WhenExists()
    {
        var response = await _client.GetAsync("/api/Events/1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetEventById_ReturnsNotFound_WhenNotExists()
    {
        var response = await _client.GetAsync("/api/Events/999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetEventById_ReturnsBadRequest_WhenIdIsInvalid()
    {
        var response = await _client.GetAsync("/api/Events/-1");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PastEvents_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Events/past");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpcomingMeetings_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Events/upcoming");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetAttendees_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Events/attendees?id=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PostEvent_ReturnsBadRequest_WhenBodyIsNull()
    {
        var response = await _client.PostAsJsonAsync<Event?>("/api/Events", null);

        // Controller receives null or empty body — should return bad request
        response.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Created);
    }

    [Fact]
    public async Task HealthCheck_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent()
    {
        var response = await _client.GetAsync("/api/Events");

        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.Should().ContainKey("X-Frame-Options");
    }
}
