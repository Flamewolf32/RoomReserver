using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoomReserver.Dtos;

namespace RoomReserver.Tests.Integration;

public class ApiIntegrationTests : IClassFixture<TestAppFactory>
{
    private readonly TestAppFactory _factory;
    private readonly HttpClient _client;

    public ApiIntegrationTests(TestAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    private static RoomWriteDto NewRoom(string code) => new()
    {
        Code = code, Name = "Test Room", Capacity = 10, HasProjector = true, BuildingId = 1
    };

    private async Task<string> LoginAsync(string settingsSection)
    {
        var config = _factory.Services.GetRequiredService<IConfiguration>();
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = config[$"{settingsSection}:Email"]!,
            Password = config[$"{settingsSection}:Password"]!
        });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        return body!.Token;
    }

    [Fact]
    public async Task PostRoom_WithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", NewRoom("TST-1"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetRooms_WithoutToken_Returns200AndSeededRooms()
    {
        var rooms = await _client.GetFromJsonAsync<List<RoomDto>>("/api/rooms");

        Assert.NotNull(rooms);
        Assert.Contains(rooms!, r => r.Code == "BLK-02");
    }

    [Fact]
    public async Task PostRoom_AsStudent_Returns403()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/rooms") { Content = JsonContent.Create(NewRoom("TST-2")) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("SeedStudent"));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostRoom_AsStaff_Returns201WithLocation()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/rooms") { Content = JsonContent.Create(NewRoom("TST-3")) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("SeedAdmin"));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto { Email = "student@roomreserver.test", Password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MyBookingsPage_WhenNotLoggedIn_RedirectsToLogin()
    {
        var response = await _client.GetAsync("/Bookings/Mine");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.OriginalString);
    }
}
