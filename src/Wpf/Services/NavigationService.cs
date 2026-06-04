using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace Migrix.Wpf.Services;

public sealed class NavigationService
{
    private readonly Dictionary<Type, Func<UserControl>> _views = [];
    private ContentControl? _host;

    public event Action<Type>? NavigationChanged;

    public void Initialize(ContentControl host)
    {
        _host = host;
    }

    public void Register<TView>(Func<UserControl> factory) where TView : UserControl
    {
        _views[typeof(TView)] = factory;
    }

    public void NavigateTo<TView>() where TView : UserControl
    {
        if (_host == null)
            throw new InvalidOperationException("Navigation host not initialized.");

        if (_views.TryGetValue(typeof(TView), out var factory))
        {
            var view = factory();
            _host.Content = view;
            NavigationChanged?.Invoke(typeof(TView));
        }
        else
        {
            throw new KeyNotFoundException($"View '{typeof(TView).Name}' not registered.");
        }
    }

    public void NavigateTo(Type viewType)
    {
        if (_host == null)
            throw new InvalidOperationException("Navigation host not initialized.");

        if (_views.TryGetValue(viewType, out var factory))
        {
            var view = factory();
            _host.Content = view;
            NavigationChanged?.Invoke(viewType);
        }
        else
        {
            throw new KeyNotFoundException($"View '{viewType.Name}' not registered.");
        }
    }
}
