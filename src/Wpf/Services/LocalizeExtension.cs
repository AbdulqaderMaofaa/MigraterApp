using System.Windows;
using System.Windows.Markup;

namespace Migrix.Wpf.Services;

public sealed class LocalizeExtension : MarkupExtension
{
    public string Key { get; set; } = string.Empty;

    public LocalizeExtension() { }

    public LocalizeExtension(string key)
    {
        Key = key;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        try
        {
            return LocalizationService.Instance[Key];
        }
        catch
        {
            return Key;
        }
    }
}
