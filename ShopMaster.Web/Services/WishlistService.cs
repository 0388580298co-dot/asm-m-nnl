using System.Text.Json;
namespace ShopMaster.Web.Services;
public class WishlistService(IHttpContextAccessor accessor)
{
    private const string Key = "SHOPMASTER_WISHLIST";
    private ISession Session => accessor.HttpContext!.Session;
    public List<int> Get() => JsonSerializer.Deserialize<List<int>>(Session.GetString(Key) ?? "[]") ?? new();
    public bool Contains(int productId) => Get().Contains(productId);
    public bool Toggle(int productId)
    {
        var ids = Get();
        var added = !ids.Contains(productId);
        if (added) ids.Add(productId); else ids.Remove(productId);
        Session.SetString(Key, JsonSerializer.Serialize(ids.Distinct().ToList()));
        return added;
    }
    public void Remove(int productId) { var ids = Get(); ids.Remove(productId); Session.SetString(Key, JsonSerializer.Serialize(ids)); }
}