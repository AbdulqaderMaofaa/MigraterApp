namespace Migrix.Wpf.Services;

public sealed record QuickAccessItem(string NameEn, string NameAr, Type ViewType);

public sealed class QuickAccessService
{
    private readonly NavigationService _navigation;
    private readonly List<QuickAccessItem> _items = [];

    public IReadOnlyList<QuickAccessItem> Items => _items;

    public QuickAccessService(NavigationService navigation)
    {
        _navigation = navigation;
    }

    public void Register(string nameEn, string nameAr, Type viewType)
    {
        _items.Add(new QuickAccessItem(nameEn, nameAr, viewType));
    }

    public IEnumerable<QuickAccessItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _items;

        var q = query.Trim();
        return _items.Where(i =>
            i.NameEn.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            i.NameAr.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    public void NavigateTo(QuickAccessItem item)
    {
        _navigation.NavigateTo(item.ViewType);
    }
}
