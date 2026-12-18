using Application.Ads.DTOs;
using Application.Ads.Queries;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace WebUI.ViewComponents;

public class AdViewComponent(IMediator mediator, IConfiguration configuration) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string slotKey)
    {
        var enableAds = configuration.GetValue<bool>("Ads:EnableAdSense", false);
        if (!enableAds)
        {
            return Content(string.Empty);
        }

        var key = (typeof(AdViewComponent), slotKey);
        if (HttpContext.Items[key] is not List<AdPlacementDTO> placements)
        {
            placements = await mediator.Send(new GetActiveAdBySlotKeyQuery(slotKey), HttpContext.RequestAborted);
            HttpContext.Items[key] = placements;
        }

        var activeAd = placements.Count == 0 ? null : placements[Random.Shared.Next(placements.Count)];
        return View(activeAd);
    }
}
