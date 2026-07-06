using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Dtos;
using BeeProcure.Application.Services;
using BeeProcure.Domain.Suppliers;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController(SupplierService service, IRepository<Supplier> suppliers) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await suppliers.ListAsync());

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterSupplierDto dto) => Ok(await service.RegisterAsync(dto));

    [HttpPost("{id:guid}/verify")]
    public async Task<IActionResult> Verify(Guid id, [FromQuery] bool approve = true) =>
        Ok(await service.VerifyAsync(id, approve));
}
