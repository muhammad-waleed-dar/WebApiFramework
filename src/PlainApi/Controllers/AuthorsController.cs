using Microsoft.AspNetCore.Mvc;
using PlainApi.Data;
using PlainApi.Models;

namespace PlainApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthorsController : ControllerBase
{
    private readonly AppDbContext _db;
    public AuthorsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await Paging.Apply(_db.Authors, Request));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id) =>
        Ok(await _db.Authors.FindAsync(id) ?? throw new KeyNotFoundException($"Author {id} not found"));

    [HttpPost]
    public async Task<IActionResult> Create(Author author)
    {
        _db.Authors.Add(author);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = author.Id }, author);
    }
}
