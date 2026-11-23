using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace SchoolManagementASPBackend.Paging;

internal sealed class PageSorting<T>(
    Dictionary<string, Expression<Func<T, object?>>> fields,
    Expression<Func<T, object?>> uniqueKey)
{
    private IOrderedQueryable<T> Order(
        IQueryable<T> source,
        PageQuery query,
        string defaultField,
        bool defaultDescending,
        Expression<Func<T, object?>>? defaultSecondary,
        Expression<Func<T, object?>>? defaultKey = null)
    {
        query.Validate();
        var useDefault = string.IsNullOrWhiteSpace(query.SortBy);
        var field = useDefault ? defaultField : query.SortBy!;
        var key = useDefault ? defaultKey : null;
        if (key is null && !fields.TryGetValue(field, out key))
            throw new ArgumentException($"SortBy must be {string.Join(", ", fields.Keys)}.");

        var descending = query.RequestedDescending ?? (useDefault && defaultDescending);
        var ordered = Apply(source, key!, descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy));
        if (useDefault && defaultSecondary is not null)
            ordered = Apply(ordered, defaultSecondary, nameof(Queryable.ThenBy));

        return Apply(ordered, uniqueKey, nameof(Queryable.ThenBy));
    }

    public async Task<(List<T> Items, int TotalCount)> ReadAsync(
        IQueryable<T> source,
        PageQuery query,
        string defaultField,
        CancellationToken cancellationToken,
        bool defaultDescending = false,
        Expression<Func<T, object?>>? defaultSecondary = null)
    {
        var ordered = Order(source, query, defaultField, defaultDescending, defaultSecondary);
        var count = await source.CountAsync(cancellationToken);
        var items = query.Offset >= count
            ? []
            : await ordered.Skip((int)query.Offset).Take(query.PageSize).ToListAsync(cancellationToken);
        return (items, count);
    }

    public (List<T> Items, int TotalCount) Read(
        IReadOnlyCollection<T> source,
        PageQuery query,
        string defaultField = "",
        Expression<Func<T, object?>>? defaultKey = null)
    {
        var ordered = Order(source.AsQueryable(), query, defaultField, false, null, defaultKey);
        var items = query.Offset >= source.Count
            ? []
            : ordered.Skip((int)query.Offset).Take(query.PageSize).ToList();
        return (items, source.Count);
    }

    private static IOrderedQueryable<T> Apply(
        IQueryable<T> source, Expression<Func<T, object?>> key, string method)
    {
        // Remove boxing so SQL and LINQ compare values using their original key type.
        var body = key.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion
            ? conversion.Operand
            : key.Body;
        var typedKey = Expression.Lambda(body, key.Parameters);
        var call = Expression.Call(typeof(Queryable), method, [typeof(T), body.Type],
            source.Expression, Expression.Quote(typedKey));
        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(call);
    }
}
