using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using Migrix.Shared.Localization;

namespace Migrix.Wpf.Services
{
    public sealed class LocalizationService : INotifyPropertyChanged
    {
        private static readonly Lazy<LocalizationService> _instance = new(() => new LocalizationService());
        public static LocalizationService Instance => _instance.Value;

        public bool IsArabic => LocalizedStrings.IsArabic;
        public string LanguageLabel => IsArabic ? "English" : "العربية";
        public bool IsRtl => IsArabic;

        public string this[string key] => LocalizedStrings.Get(key);

        public ICommand ToggleLanguageCommand { get; }

        public LocalizationService()
        {
            LocalizedStrings.SetCulture("ar-SA");
            ToggleLanguageCommand = new DelegateCommand(_ => ToggleLanguage());
        }

        public void SetLanguage(string cultureName)
        {
            LocalizedStrings.SetCulture(cultureName);
            RaiseAllProperties();
        }

        public void ToggleLanguage()
        {
            SetLanguage(IsArabic ? "en-US" : "ar-SA");
        }

        private void RaiseAllProperties()
        {
            OnPropertyChanged(nameof(IsArabic));
            OnPropertyChanged(nameof(LanguageLabel));
            OnPropertyChanged(nameof(IsRtl));
            OnPropertyChanged(null);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string? propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private sealed class DelegateCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
        {
#pragma warning disable CS0067
            public event EventHandler? CanExecuteChanged;
#pragma warning restore CS0067
            public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
            public void Execute(object? parameter) => execute(parameter);
        }
    }
}
