using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Services;
using BeeProcure.Domain.Requisitions;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

[ApiController]
[Route("api/requisitions")]
public class RequisitionsController(RequisitionService service, IRepository<Requisition> requisitions) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await requisitions.ListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(CreateRequisitionDto dto) => Ok(await service.CreateAsync(dto));

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id) => Ok(await service.SubmitAsync(id));

    [HttpGet("tasks")]
    public async Task<IActionResult> MyTasks([FromHeader(Name = "X-Demo-Role")] string role = "Guest") =>
        Ok(await service.PendingTasksForRoleAsync(role));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, Guid taskId, ActionTaskDto dto) =>
        Ok(await service.ActionAsync(id, taskId, true, dto.Comments));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, Guid taskId, ActionTaskDto dto) =>
        Ok(await service.ActionAsync(id, taskId, false, dto.Comments));
}
