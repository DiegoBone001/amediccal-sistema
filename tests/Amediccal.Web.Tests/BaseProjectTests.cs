using Amediccal.Web.Controllers;
using Amediccal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amediccal.Web.Tests;

public class BaseProjectTests
{
    [Fact]
    public async Task DatabaseHealthService_ReportNotConfigured_WhenConnectionIsMissing()
    {
        var configuration = new ConfigurationBuilder().Build();
        await using var services = new ServiceCollection().BuildServiceProvider();
        var service = new DatabaseHealthService(configuration, services);

        var status = await service.CheckAsync();

        Assert.False(status.IsConfigured);
        Assert.False(status.IsConnected);
    }

    [Fact]
    public void HomeIndex_ReturnsView()
    {
        var controller = new HomeController(
            NullLogger<HomeController>.Instance);

        var result = controller.Index();

        Assert.IsType<ViewResult>(result);
    }
}