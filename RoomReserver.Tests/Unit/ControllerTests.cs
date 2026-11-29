using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RoomReserver.Controllers;
using RoomReserver.Controllers.Api;
using RoomReserver.Dtos;
using RoomReserver.Models;

namespace RoomReserver.Tests.Unit;

public class ControllerTests
{
    [Fact]
    public async Task RoomsDetails_WhenRoomExists_ReturnsViewWithRoom()
    {
        using var db = TestDb.Create();
        var controller = new RoomsController(db, NullLogger<RoomsController>.Instance);

        var result = await controller.Details(2);

        var view = Assert.IsType<ViewResult>(result);
        var room = Assert.IsType<Room>(view.Model);
        Assert.Equal("BLK-02", room.Code);
    }

    [Fact]
    public async Task RoomsDetails_WhenRoomMissing_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var controller = new RoomsController(db, NullLogger<RoomsController>.Instance);

        var result = await controller.Details(9999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ApiGetById_WhenRoomMissing_Returns404()
    {
        using var db = TestDb.Create();
        var controller = new RoomsApiController(db, NullLogger<RoomsApiController>.Instance, new FakeEnvironment());

        var result = await controller.GetById(9999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task ApiGetById_WhenRoomExists_ReturnsDto()
    {
        using var db = TestDb.Create();
        var controller = new RoomsApiController(db, NullLogger<RoomsApiController>.Instance, new FakeEnvironment());

        var result = await controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<RoomDto>(ok.Value);
        Assert.Equal("BLK-01", dto.Code);
        Assert.Equal("Block A", dto.BuildingName);
    }

    private class FakeEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "RoomReserver";
        public string WebRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; } = null!;
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
