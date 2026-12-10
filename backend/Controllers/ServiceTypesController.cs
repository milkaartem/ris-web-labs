using Backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

[ApiController]
[Route("api/service-types")]
[Authorize]
public class ServiceTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ServiceTypesController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Получить активный справочник категорий академических услуг деканата.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var items = await _db.ServiceTypes
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description
            })
            .ToListAsync(ct);

        return Ok(items);
    }
}
