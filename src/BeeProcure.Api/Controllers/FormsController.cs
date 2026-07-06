using BeeProcure.Application.Abstractions;
using BeeProcure.Domain.Configuration;
using Microsoft.AspNetCore.Mvc;

namespace BeeProcure.Api.Controllers;

/// <summary>The frontend form engine pulls its component tree from here.</summary>
[ApiController]
[Route("api/forms")]
public class FormsController(IRepository<FormDefinition> forms) : ControllerBase
{
    [HttpGet("{name}")]
    public async Task<IActionResult> Get(string name)
    {
        var list = await forms.ListAsync(f => f.Name == name && f.IsPublished);
        var form = list.OrderByDescending(f => f.Version).FirstOrDefault();
        return form is null ? NotFound() : Ok(new { form.Name, form.Module, form.Version, form.Markup });
    }
}
