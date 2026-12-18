using Application.Abstractions;
using Application.Ads.DTOs;
using Domain.Entities;
using MapsterMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Ads.Queries;

public record GetActiveAdBySlotKeyQuery(string SlotKey) : IRequest<List<AdPlacementDTO>>;

public class GetActiveAdBySlotKeyQueryHandler(
    IRepository<AdPlacement> repoPlacement,
    IMapper mapper
) : IRequestHandler<GetActiveAdBySlotKeyQuery, List<AdPlacementDTO>>
{
    public async Task<List<AdPlacementDTO>> Handle(GetActiveAdBySlotKeyQuery request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var placements = await repoPlacement.Query()
            .Include(p => p.AdSlot)
            .Include(p => p.AdCreative)
            .Where(p => p.AdSlot.Key == request.SlotKey)
            .Where(p => p.IsActive && p.AdSlot.IsActive)
            .Where(p => (p.StartAt == null || p.StartAt <= now) && (p.EndAt == null || p.EndAt >= now))
            .ToListAsync(ct);

        return placements.Select(p => mapper.Map<AdPlacementDTO>(p)).ToList();
    }
}
