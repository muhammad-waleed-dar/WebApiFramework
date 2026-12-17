using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using WebApiFramework.Models;

namespace WebApiFramework;

public static class QueryExtensions
{
    // Filters, sorts and pages any IQueryable. Only allowedFields can be used.
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> q, QueryParams p, FrameworkOptions o, params string[] allowedFields)
    {
        var allowed = new HashSet<string>(allowedFields, StringComparer.OrdinalIgnoreCase);

        // 1. Page and page size, limited by the options
        var page = p.Page < 1 ? 1 : p.Page;
        var pageSize = p.PageSize <= 0 ? o.Paging.DefaultPageSize : p.PageSize;
        if (pageSize > o.Paging.MaxPageSize) pageSize = o.Paging.MaxPageSize;

        // 2. Filter, then sort
        q = ApplyFilters(q, p, allowed);
        q = ApplySort(q, p.Sort, allowed);

        // 3. Count all matches, then take one page
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    private static PropertyInfo? FindProperty<T>(string name) =>
        typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

    private static IQueryable<T> ApplyFilters<T>(IQueryable<T> q, QueryParams p, HashSet<string> allowed)
    {
        foreach (var (name, value) in p.Filters)
        {
            // Fields that are not allowed are ignored
            if (!allowed.Contains(name)) continue;
            var prop = FindProperty<T>(name);
            if (prop == null) continue;

            var x = Expression.Parameter(typeof(T), "x");
            var member = Expression.Property(x, prop);
            Expression test;

            if (prop.PropertyType == typeof(string))
            {
                // Text field: x.Title.Contains(value)
                var contains = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;
                test = Expression.Call(member, contains, Expression.Constant(value));
            }
            else
            {
                // Number field: x.Year == value
                try
                {
                    var target = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                    var converted = Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
                    test = Expression.Equal(member, Expression.Constant(converted, prop.PropertyType));
                }
                catch
                {
                    continue;   // the value could not be converted, ignore this filter
                }
            }

            q = q.Where(Expression.Lambda<Func<T, bool>>(test, x));
        }
        return q;
    }

    private static IQueryable<T> ApplySort<T>(IQueryable<T> q, string? sort, HashSet<string> allowed)
    {
        // With no sort given, order by id so the pages are always in the same order
        if (string.IsNullOrWhiteSpace(sort)) sort = "id";

        // "price:desc" -> field "price", direction "desc"
        var parts = sort.Split(':');
        var field = parts[0];
        var desc = parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase);

        if (!allowed.Contains(field)) return q;
        var prop = FindProperty<T>(field);
        if (prop == null) return q;

        // Build x => x.Field, then call OrderBy or OrderByDescending
        var x = Expression.Parameter(typeof(T), "x");
        var lambda = Expression.Lambda(Expression.Property(x, prop), x);
        var methodName = desc ? "OrderByDescending" : "OrderBy";

        var call = Expression.Call(typeof(Queryable), methodName,
            new[] { typeof(T), prop.PropertyType }, q.Expression, Expression.Quote(lambda));
        return q.Provider.CreateQuery<T>(call);
    }
}