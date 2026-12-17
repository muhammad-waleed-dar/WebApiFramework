using Microsoft.AspNetCore.Http;

namespace WebApiFramework;

// Holds the URL values: ?page=2&pageSize=5&sort=price:desc&authorId=1
public class QueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 0;      // 0 means "use the default"
    public string? Sort { get; set; }           // example: "price:desc"
    public Dictionary<string, string> Filters { get; set; } = new();

    // Reads the query string. Any key that is not page/pageSize/sort is a filter.
    public static QueryParams FromRequest(HttpRequest request)
    {
        var p = new QueryParams();
        foreach (var item in request.Query)
        {
            var key = item.Key;
            var value = item.Value.ToString();

            if (key.Equals("page", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(value, out var page);
                p.Page = page;
            }
            else if (key.Equals("pageSize", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(value, out var size);
                p.PageSize = size;
            }
            else if (key.Equals("sort", StringComparison.OrdinalIgnoreCase))
            {
                p.Sort = value;
            }
            else
            {
                p.Filters[key] = value;
            }
        }
        return p;
    }
}