using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;

namespace Turabi_Ecommerce.Application.Common.Services;

public sealed record NotificationText(string Code, string Title, string Message);

// Only immutable snapshots are shared across scopes. Never retain a DbContext.
public sealed class NotificationTemplateCache
{
    private sealed record Snapshot(int Version, DateTime Expires, IReadOnlyDictionary<string, NotificationText> Items);
    private volatile Snapshot? snapshot;
    private readonly SemaphoreSlim gate = new(1, 1);
    private int version;

    public void Invalidate()
    {
        Interlocked.Increment(ref version);
        snapshot = null;
    }

    internal async Task<IReadOnlyDictionary<string, NotificationText>> GetAsync(
        IApplicationDbContext db, CancellationToken ct)
    {
        var current = snapshot;
        if (current != null && current.Version == Volatile.Read(ref version) && current.Expires > DateTime.UtcNow) return current.Items;
        await gate.WaitAsync(ct);
        try
        {
            current = snapshot;
            if (current != null && current.Version == Volatile.Read(ref version) && current.Expires > DateTime.UtcNow) return current.Items;
            var start = Volatile.Read(ref version);
            var rows = await db.SystemLookups.AsNoTracking()
                .Where(x => x.Type == NotificationTemplates.Type && x.IsActive && !x.IsDeleted)
                .Select(x => new NotificationText(x.Code, x.Subject ?? "", x.Body ?? ""))
                .ToListAsync(ct);
            var items = rows.Where(x => NotificationTemplates.Valid(x.Code, x.Title, x.Message))
                .ToDictionary(x => x.Code);
            snapshot = new(start, DateTime.UtcNow.AddMinutes(2), items);
            return items;
        }
        finally { gate.Release(); }
    }
}

public sealed class NotificationTemplates(IApplicationDbContext db, NotificationTemplateCache cache)
{
    public const string Type = "NOTIFICATION_TEMPLATE";
    private static readonly Regex Token = new(@"\{([A-Za-z]+)\}", RegexOptions.NonBacktracking);
    private static readonly Dictionary<string, string[]> Required = new()
    {
        ["UI_IMAGE_LIMIT"] = [],
        ["UI_IMAGE_SELECTION"] = ["Quantity"],
        ["UI_IMAGE_UPLOAD_FAILED"] = [],
        ["UI_IMAGE_UPDATE_FAILED"] = [],
        ["UI_PHOTO_UPDATED"] = [],
        ["UI_PHOTO_REMOVED"] = [],
        ["UI_SESSION_CHECK_FAILED"] = [],
        ["UI_SESSION_EXPIRED"] = [],
        ["UI_DASHBOARD_FAILED"] = [],
        ["UI_SESSION_START_FAILED"] = [],
        ["UI_SIGNED_IN"] = [],
        ["UI_SIGN_IN_UNAVAILABLE"] = [],
        ["UI_SIGN_IN_FAILED"] = [],
        ["UI_REGISTER_FAILED"] = [],
        ["UI_REGISTERED"] = [],
        ["UI_REGISTER_SIGN_IN"] = [],
        ["UI_CUSTOMER_DEACTIVATED"] = [],
        ["UI_CUSTOMER_REACTIVATED"] = [],
        ["UI_CUSTOMER_STATUS_FAILED"] = [],
        ["UI_INVALID_QUANTITY"] = [],
        ["UI_CART_CLEARED"] = [],
        ["UI_CART_CLEAR_FAILED"] = [],
        ["UI_CART_EMPTY"] = [],
        ["UI_OUT_OF_STOCK"] = [],
        ["UI_INSUFFICIENT_STOCK"] = [],
        ["UI_CART_FAILED"] = [],
        ["UI_CART_ADD_FAILED"] = [],
        ["UI_CART_ADDED"] = ["ProductName"],
        ["UI_ORDER_CANCELLED"] = [],
        ["UI_CANCEL_FAILED"] = [],
        ["UI_CATEGORY_SAVE_FAILED"] = [],
        ["UI_CATEGORY_SAVED"] = [],
        ["UI_CATEGORY_DELETE_FAILED"] = [],
        ["UI_CATEGORY_DELETED"] = [],
        ["UI_SIGN_OUT_FAILED"] = [],
        ["UI_SIGNED_OUT"] = [],
        ["UI_ORDERS_FAILED"] = [],
        ["UI_STATUS_FAILED"] = [],
        ["UI_STATUS_UPDATED"] = ["OrderStatus"],
        ["UI_PRODUCT_SAVE_FAILED"] = [],
        ["UI_PRODUCT_CREATED"] = [],
        ["UI_PRODUCT_UPDATED"] = [],
        ["UI_PRODUCT_DELETE_FAILED"] = [],
        ["UI_PRODUCT_DELETED"] = [],
        ["UI_LOOKUP_SAVE_FAILED"] = [],
        ["UI_LOOKUP_SAVED"] = [],
        ["ADMIN_NEW_ORDER"] = ["OrderId"],
        ["ADMIN_ORDER_CANCELLED"] = ["OrderId"],
        ["ADMIN_ORDER_STATUS"] = ["OrderId", "OrderStatus"],
        ["CUSTOMER_ORDER_CANCELLED"] = ["OrderId"],
        ["CUSTOMER_ORDER_STATUS"] = ["OrderId", "OrderStatus"],
        ["STOCK_RESTORED"] = ["ProductName"],
        ["STOCK_EMPTY"] = ["ProductName"],
        ["STOCK_LOW"] = ["ProductName", "Quantity"],
        ["UI_QUANTITY_UPDATED"] = [],
        ["UI_ITEM_REMOVED"] = [],
        ["UI_ORDER_PLACED"] = [],
        ["UI_LOGIN_REQUIRED"] = [],
        ["UI_LOGIN_INVALID"] = [],
        ["UI_ACCOUNT_INACTIVE"] = [],
        ["UI_ACCOUNT_CHANGED"] = [],
        ["UI_REGISTER_REQUIRED"] = [],
        ["UI_EMAIL_TAKEN"] = [],
    };

    public static bool Valid(string code, string? title, string? message)
    {
        if (!Required.TryGetValue(code, out var required) ||
            string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message) ||
            title.Length > 160 || message.Length > 400) return false;

        var text = title + "\n" + message;
        return Token.Replace(text, "").IndexOfAny(['{', '}', '<', '>']) < 0 &&
            new HashSet<string>(Token.Matches(text).Select(m => m.Groups[1].Value)).SetEquals(required);
    }

    public async Task<NotificationText[]> PublicAsync(CancellationToken ct)
        => (await cache.GetAsync(db, ct)).Values
            .Where(x => x.Code.StartsWith("UI_", StringComparison.Ordinal)).ToArray();

    // Read one committed set inside the order transaction. Another API instance may
    // have saved the templates after this process populated its general cache.
    public async Task<(NotificationText Admin, NotificationText Customer, NotificationText? Toast)>
        ResolveOrderStatusAsync(int orderId, string status, CancellationToken ct)
    {
        const string admin = "ADMIN_ORDER_STATUS";
        const string customer = "CUSTOMER_ORDER_STATUS";
        const string toast = "UI_STATUS_UPDATED";
        var rows = await db.SystemLookups.AsNoTracking()
            .Where(x => x.Type == Type && x.IsActive && !x.IsDeleted &&
                (x.Code == admin || x.Code == customer || x.Code == toast))
            .Select(x => new NotificationText(x.Code, x.Subject ?? "", x.Body ?? ""))
            .ToListAsync(ct);
        var items = rows.Where(x => Valid(x.Code, x.Title, x.Message)).ToDictionary(x => x.Code);
        (string Key, object Value)[] values = [("OrderId", orderId), ("OrderStatus", status)];
        return (RenderTemplate(items, admin, values), RenderTemplate(items, customer, values),
            items.ContainsKey(toast) ? RenderTemplate(items, toast, values) : null);
    }

    public async Task<NotificationText> ResolveAsync(string code, CancellationToken ct,
        params (string Key, object Value)[] values)
    {
        var items = await cache.GetAsync(db, ct);
        return RenderTemplate(items, code, values);
    }

    private static NotificationText RenderTemplate(IReadOnlyDictionary<string, NotificationText> items,
        string code, (string Key, object Value)[] values)
    {
        if (!items.TryGetValue(code, out var row))
            return new(code, "Notification", "Open the related item for details.");

        var args = values.ToDictionary(x => x.Key, x => x.Value.ToString() ?? "");
        // One pass, plain text only. Values are never parsed as tokens or markup.
        string Render(string text, int limit)
        {
            var result = Token.Replace(text, m => args[m.Groups[1].Value]);
            if (result.Length <= limit) return result;
            var end = char.IsHighSurrogate(result[limit - 2]) ? limit - 2 : limit - 1;
            return result[..end] + "…";
        }
        return new(code, Render(row.Title, 160), Render(row.Message, 400));
    }
}
