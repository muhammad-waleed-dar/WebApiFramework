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
public class BooksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly FrameworkOptions _options;

    public BooksController(AppDbContext db, FrameworkOptions options)
    {
        _db = db;
        _options = options;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<Book>), 200)]
    public async Task<IActionResult> GetAll()
    {
        var p = QueryParams.FromRequest(Request);
        return Ok(await _db.Books.ToPagedResultAsync(p, _options, "id", "title", "year", "price", "authorId"));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Book), 200)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var book = await _db.Books.FindAsync(id);
        return book == null ? NotFound() : Ok(book);
    }

    [HttpPost]
    [ProducesResponseType(typeof(Book), 201)]
    public async Task<IActionResult> Create(Book input)
    {
        // The author must exist
        if (!await _db.Authors.AnyAsync(a => a.Id == input.AuthorId)) return BadRequest();
        _db.Books.Add(input);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = input.Id }, input);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Book), 200)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> Update(int id, Book input)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        if (!await _db.Authors.AnyAsync(a => a.Id == input.AuthorId)) return BadRequest();
        book.Title = input.Title;
        book.Year = input.Year;
        book.Price = input.Price;
        book.AuthorId = input.AuthorId;
        await _db.SaveChangesAsync();
        return Ok(book);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 404)]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}