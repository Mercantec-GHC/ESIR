using System.Text.Json;
using System.Text.Json.Serialization;
using ESIR.Web.Api.Controllers;
using ESIR.Web.Api.Filters;
using ESIR.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ESIR.Web.Tests;

/// <summary>
/// Drives the device API with a simulated robot. No real robot is involved and nothing is sent over a network.
/// </summary>
public class DeviceApiTests
{
    // The same JSON settings as Program.cs: camelCase names, camelCase enum values as text.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static T Body<T>(IActionResult result) where T : class =>
        Assert.IsType<T>(Assert.IsType<OkObjectResult>(result).Value);

    private static JsonElement ToJson(object value) => JsonDocument.Parse(JsonSerializer.Serialize(value, Json)).RootElement;

    [Fact]
    public void An_emotion_still_reaches_the_robot_with_its_old_fields()
    {
        var store = new RobotStore(new FakeClock());
        var controller = new DeviceController(store);
        var queued = store.Enqueue("tired")!;

        var json = ToJson(Body<DeviceCommand>(controller.GetNextCommand("esir-01", null)));

        Assert.Equal(queued.Id, json.GetProperty("id").GetGuid());
        Assert.Equal("tired", json.GetProperty("emotion").GetString());
        Assert.Equal("pending", json.GetProperty("status").GetString());
        Assert.Equal("emotion", json.GetProperty("type").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("action").ValueKind);

        Assert.IsType<NoContentResult>(controller.ReportStatus("esir-01", new StatusReport(queued.Id, CommandStatus.Completed)));
        Assert.IsType<NoContentResult>(controller.GetNextCommand("esir-01", null));
    }

    [Theory]
    [InlineData(null, false)]            // old firmware: no capabilities
    [InlineData("controls", false)]      // not the exact word
    [InlineData("other, CONTROL", true)] // comma list, case-insensitive
    public void Control_commands_only_reach_a_robot_that_announces_support(string? capabilities, bool expectControl)
    {
        var store = new RobotStore(new FakeClock());
        var controller = new DeviceController(store);
        store.EnqueueControl(ControlAction.Stop);

        var result = controller.GetNextCommand("esir-01", capabilities);

        if (expectControl)
        {
            var command = Body<DeviceCommand>(result);
            Assert.Equal("control", command.Type);
            Assert.Equal("stop", command.Action);
            Assert.Equal("", ToJson(command).GetProperty("emotion").GetString()); // contract: emotion is empty
        }
        else
        {
            Assert.IsType<NoContentResult>(result); // the Stop waits and the old robot is never told about it
            store.Enqueue("sad");
            Assert.Equal("emotion", Body<DeviceCommand>(controller.GetNextCommand("esir-01", capabilities)).Type);
        }
    }

    [Fact]
    public void A_simulated_robot_receives_a_stop_and_its_reports_are_checked()
    {
        var clock = new FakeClock();
        var store = new RobotStore(clock);
        var controller = new DeviceController(store);
        var stop = store.EnqueueControl(ControlAction.Stop).Command;

        Assert.Equal(stop.Id, Body<DeviceCommand>(controller.GetNextCommand("esir-01", "control")).Id);

        Assert.IsType<BadRequestResult>(controller.ReportStatus("esir-01", new StatusReport(stop.Id, CommandStatus.Expired)));
        Assert.IsType<NotFoundResult>(controller.ReportStatus("esir-01", new StatusReport(Guid.NewGuid(), CommandStatus.Accepted)));
        Assert.IsType<NoContentResult>(controller.ReportStatus("esir-01", new StatusReport(stop.Id, CommandStatus.Accepted)));
        Assert.Equal(CommandStatus.Accepted, store.GetSnapshot().LastControl!.Status); // received, not completed
        Assert.IsType<NoContentResult>(controller.ReportStatus("esir-01", new StatusReport(stop.Id, CommandStatus.Completed)));
        Assert.Equal(CommandStatus.Completed, store.GetSnapshot().LastControl!.Status);
        Assert.IsType<NoContentResult>(controller.GetNextCommand("esir-01", "control"));

        var resume = store.EnqueueControl(ControlAction.Resume).Command;
        clock.Advance(TimeSpan.FromSeconds(31));
        Assert.IsType<ConflictResult>(controller.ReportStatus("esir-01", new StatusReport(resume.Id, CommandStatus.Accepted)));
    }

    // ---- X-Device-Key authorization is unchanged ----

    [Theory]
    [InlineData("esir-01", "secret", "secret", null)]                      // right key: passes
    [InlineData("esir-01", "wrong", "secret", typeof(UnauthorizedResult))] // wrong key
    [InlineData("esir-01", "", "secret", typeof(UnauthorizedResult))]      // no key sent
    [InlineData("esir-01", "", "", typeof(UnauthorizedResult))]            // device with an empty configured key
    [InlineData("other-robot", "secret", "secret", typeof(NotFoundResult))] // unknown device
    public void The_device_key_check_is_unchanged(string deviceId, string sentKey, string configuredKey, Type? expectedResult)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Devices:0:Id"] = "esir-01",
            ["Devices:0:Key"] = configuredKey,
        }).Build();
        var http = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider(),
        };
        http.Request.RouteValues["deviceId"] = deviceId;
        if (sentKey != "") http.Request.Headers[RequireDeviceKeyAttribute.KeyHeader] = sentKey;
        var context = new ActionExecutingContext(
            new ActionContext(http, new RouteData(http.Request.RouteValues), new ActionDescriptor()),
            new List<IFilterMetadata>(), new Dictionary<string, object?>(), controller: new object());

        new RequireDeviceKeyAttribute().OnActionExecuting(context);

        if (expectedResult is null) Assert.Null(context.Result);
        else Assert.IsType(expectedResult, context.Result);
    }

    [Fact]
    public void Both_device_routes_still_require_the_device_key()
    {
        foreach (var name in new[] { nameof(DeviceController.GetNextCommand), nameof(DeviceController.ReportStatus) })
            Assert.NotNull(Attribute.GetCustomAttribute(typeof(DeviceController).GetMethod(name)!, typeof(RequireDeviceKeyAttribute)));
    }
}
