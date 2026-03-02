using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ELSO.Modernized.Data;
using ELSO.Modernized.Model;
using ELSO.Modernized.Tests.Helpers;

namespace ELSO.Modernized.Tests
{
    public class EventsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public EventsControllerIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private HttpClient CreateSeededClient(Action<ELSODbContext>? seed = null)
        {
            var dbName = "IntegrationTestDb_" + Guid.NewGuid().ToString();
            var client = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove the real SQL Server DbContext registrations
                    var descriptorsToRemove = new List<ServiceDescriptor>();
                    foreach (var sd in services)
                    {
                        if (sd.ServiceType == typeof(DbContextOptions<ELSODbContext>) ||
                            sd.ServiceType == typeof(DbContextOptions) ||
                            sd.ServiceType == typeof(ELSODbContext))
                        {
                            descriptorsToRemove.Add(sd);
                        }
                    }
                    foreach (var sd in descriptorsToRemove)
                    {
                        services.Remove(sd);
                    }

                    services.AddDbContext<ELSODbContext>(options =>
                    {
                        options.UseInMemoryDatabase(dbName);
                    });

                    // Build the service provider and seed data
                    var sp = services.BuildServiceProvider();
                    using (var scope = sp.CreateScope())
                    {
                        var db = scope.ServiceProvider.GetRequiredService<ELSODbContext>();
                        db.Database.EnsureCreated();
                        seed?.Invoke(db);
                    }
                });
            }).CreateClient();

            return client;
        }

        [Fact]
        public async Task GetAll_Returns200()
        {
            var client = CreateSeededClient(db =>
            {
                TestHelpers.SeedFullEvent(db, eventId: 1);
            });

            var response = await client.GetAsync("/api/Events");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task GetById_ValidId_ReturnsEvent()
        {
            var client = CreateSeededClient(db =>
            {
                TestHelpers.SeedFullEvent(db, eventId: 5);
            });

            var response = await client.GetAsync("/api/Events/5");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Test Event", content);
        }

        [Fact]
        public async Task GetById_InvalidId_Returns400()
        {
            var client = CreateSeededClient();

            var response = await client.GetAsync("/api/Events/-1");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Post_CreatesEventReturns201()
        {
            var client = CreateSeededClient(db =>
            {
                db.PatternTypes.Add(new PatternType { Id = 1, PatternDescp = "Daily", CreatedDate = DateTime.Now });
                db.Roles.Add(new Role { Code = "PART", Description = "Participant", CreatedDate = DateTime.Now });
                db.Roles.Add(new Role { Code = "MDRT", Description = "Moderator", CreatedDate = DateTime.Now });
                db.SaveChanges();
            });

            var futureDate = DateTime.Now.AddDays(7);
            var evnt = new
            {
                EventName = "Integration Test Meeting",
                EventStartDate = futureDate.ToString("MM/dd/yyyy"),
                EventStartTime = "10:00 AM",
                EventEndDate = futureDate.ToString("MM/dd/yyyy"),
                EventEndTime = "11:00 AM",
                Location = "Room 300",
                IsRegistration = false,
                Organizers = new List<string>()
            };

            var json = JsonSerializer.Serialize(evnt);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("/api/Events", content);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
    }
}
