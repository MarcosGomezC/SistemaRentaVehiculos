using Microsoft.JSInterop;

namespace BlazorCTH.Client.Services
{
    public interface IThemeService
    {
        bool IsDarkMode { get; }
        event Action OnThemeChanged;
        Task ToggleTheme();
        Task InitializeTheme();
    }

    public class ThemeService : IThemeService
    {
        private readonly IJSRuntime _jsRuntime;
        private bool _isDarkMode;

        public bool IsDarkMode => _isDarkMode;
        public event Action OnThemeChanged;

        public ThemeService(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public async Task InitializeTheme()
        {
            try
            {
                var savedTheme = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "darkMode");
                _isDarkMode = savedTheme == "true";
            }
            catch
            {
                _isDarkMode = false;
            }
        }

        public async Task ToggleTheme()
        {
            _isDarkMode = !_isDarkMode;
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "darkMode", _isDarkMode.ToString().ToLower());
            OnThemeChanged?.Invoke();
        }
    }
}