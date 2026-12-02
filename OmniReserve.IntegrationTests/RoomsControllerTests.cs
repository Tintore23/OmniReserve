using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace OmniReserve.IntegrationTests;

public class RoomsControllerTests : IClassFixture<OmniReserveWebApplicationFactory>
{
    private readonly OmniReserveWebApplicationFactory _factory;

    public RoomsControllerTests(OmniReserveWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetRooms_ReturnsOk()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/rooms");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetRoomById_WhenRoomDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/rooms/{nonExistentId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoom_WithInvalidJson_ReturnsBadRequest()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var invalidPayload = new
        {
            RoomNumber = "",
            Type = 1,
            PricePerNight = -50m
        };
        using var content = new StringContent(
            JsonSerializer.Serialize(invalidPayload),
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await client.PostAsync("/api/rooms", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoom_ReturnsCreatedResponse()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var validPayload = new
        {
            RoomNumber = "999",
            Type = 2,
            PricePerNight = 500m
        };
        using var content = new StringContent(
            JsonSerializer.Serialize(validPayload),
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await client.PostAsync("/api/rooms", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }
}