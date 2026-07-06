using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Services;
using BeeProcure.Domain.Tenders;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

[ApiController]
[Route("api/tenders")]
public class TendersController(TenderService service, IRepository<Tender> tenders) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await tenders.ListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(CreateTenderDto dto) => Ok(await service.CreateAsync(dto));

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id) => Ok(await service.PublishAsync(id));

    [HttpPost("{id:guid}/bids")]
    public async Task<IActionResult> SubmitBid(Guid id, SubmitBidDto dto) => Ok(await service.SubmitBidAsync(id, dto));

    /// <summary>Blocked (403 + audit entry) until the controlled opening has happened.</summary>
    [HttpGet("{id:guid}/bids")]
    public async Task<IActionResult> ViewBids(Guid id) => Ok(await service.PeekBidsAsync(id));

    [HttpPost("{id:guid}/open")]
    public async Task<IActionResult> OpenBids(Guid id) => Ok(await service.OpenBidsAsync(id));
}
