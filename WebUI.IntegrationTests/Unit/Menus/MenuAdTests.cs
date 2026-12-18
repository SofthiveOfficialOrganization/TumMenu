using Application.Ads.DTOs;
using Application.Ads.Queries;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using WebUI.ViewComponents;

namespace WebUI.IntegrationTests.Unit.Menus;

public class MenuAdTests
{
    [Fact]
    public async Task RepeatedSlotsQueryOncePerRequestEvenWhenNoAdsAreAvailable()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetActiveAdBySlotKeyQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AdPlacementDTO>());
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Ads:EnableAdSense"] = "true";

        for (var request = 0; request < 2; request++)
        {
            var context = new DefaultHttpContext();
            foreach (var slot in new[] { "category_top", "menu_in_feed", "menu_in_feed" })
            {
                var component = new AdViewComponent(mediator.Object, config);
                component.ViewComponentContext.ViewContext.HttpContext = context;
                await component.InvokeAsync(slot);
            }
        }

        mediator.Verify(m => m.Send(It.Is<GetActiveAdBySlotKeyQuery>(q => q.SlotKey == "menu_in_feed"),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        mediator.Verify(m => m.Send(It.Is<GetActiveAdBySlotKeyQuery>(q => q.SlotKey == "category_top"),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
