using DemoApi.Data;
using DemoApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApiFramework;
using WebApiFramework.Models;

namespace DemoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthorsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly FrameworkOptions _options;

    public AuthorsController(AppDbContext db, FrameworkOptions options)
    {
        _db = db;
        _options = options;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<Author>), 200)]
    public async Task<IActionResult> GetAll()
    {
        var p = QueryParams.FromRequest(Request);
        return Ok(await _db.Authors.ToPagedResultAsync(p, _options, "id", "name"));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Author), 200)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var author = await _db.Authors.FindAsync(id);
        return author == null ? NotFound() : Ok(author);
    }

    [HttpPost]
    [ProducesResponseType(typeof(Author), 201)]
    public async Task<IActionResult> Create(Author input)
    {
        _db.Authors.Add(input);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = input.Id }, input);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Author), 200)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> Update(int id, Author input)
    {
        var author = await _db.Authors.FindAsync(id);
        if (author == null) return NotFound();
        author.Name = input.Name;
        await _db.SaveChangesAsync();
        return Ok(author);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await _db.Authors.FindAsync(id);
        if (author == null) return NotFound();
        _db.Authors.Remove(author);   // the author's books are deleted too
        await _db.SaveChangesAsync();
        return NoContent();
    }
}