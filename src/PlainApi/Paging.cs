using Microsoft.EntityFrameworkCore;
using PlainApi.Models;

namespace PlainApi;

public static class Paging
{
    // Filter by name, sort by id or name, then take one page.
    public static async Task<object> Apply(IQueryable<Author> q, HttpRequest r)
    {
        var name = r.Query["name"].ToString();
        if (!string.IsNullOrEmpty(name)) q = q.Where(a => a.Name.Contains(name));

        q = r.Query["sort"].ToString() switch
        {
            "name" => q.OrderBy(a => a.Name),
            "name:desc" => q.OrderByDescending(a => a.Name),
            "id:desc" => q.OrderByDescending(a => a.Id),
            _ => q.OrderBy(a => a.Id)
        };

        int.TryParse(r.Query["page"].ToString(), out var page);
        if (page < 1) page = 1;
        int.TryParse(r.Query["pageSize"].ToString(), out var size);
        if (size < 1) size = 10;
        if (size > 100) size = 100;

        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        return new { items, page, pageSize = size, totalCount = total, totalPages = (int)Math.Ceiling(total / (double)size) };
    }
}
