using BOMCraft.Api.Data;
using BOMCraft.Api.DTOs;
using BOMCraft.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Controllers;

[Authorize(Policy = "Viewer")]
[Route("api/subassemblies")]
public class SubassembliesController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public SubassembliesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<SubassemblyDto>>> List()
    {
        var items = await _db.Subassemblies
            .Select(s => new SubassemblyDto(s.Id, s.Name, s.Description))
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubassemblyDto>> Get(Guid id)
    {
        var s = await _db.Subassemblies.FindAsync(id);
        return s is null ? NotFound() : Ok(new SubassemblyDto(s.Id, s.Name, s.Description));
    }

    [HttpPost]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<SubassemblyDto>> Create(CreateSubassemblyRequest request)
    {
        var sub = new Subassembly
        {
            WorkspaceId = RequireWorkspaceId(),
            Name = request.Name,
            Description = request.Description
        };
        _db.Subassemblies.Add(sub);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new SubassemblyDto(sub.Id, sub.Name, sub.Description));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var s = await _db.Subassemblies.FindAsync(id);
        if (s is null) return NotFound();
        _db.Subassemblies.Remove(s);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Editor")]
    public async Task<ActionResult<SubassemblyDto>> Update(Guid id, CreateSubassemblyRequest request)
    {
        var s = await _db.Subassemblies.FindAsync(id);
        if (s is null) return NotFound();
        s.Name = request.Name;
        s.Description = request.Description;
        await _db.SaveChangesAsync();
        return Ok(new SubassemblyDto(s.Id, s.Name, s.Description));
    }
}
