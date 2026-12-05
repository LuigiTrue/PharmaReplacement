using Microsoft.JSInterop;

public class ThemeState(IJSRuntime js)
{
    public bool IsDarkMode { get; private set; } = true;
    public event Action? OnChange;
    private bool _initialized;

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        var dark = await js.InvokeAsync<bool>("repyTheme.read");
        if (_initialized) return;
        _initialized = true;
        IsDarkMode = dark;
        OnChange?.Invoke();
    }

    public async Task Toggle()
    {
        _initialized = true;
        IsDarkMode = !IsDarkMode;
        OnChange?.Invoke();
        await js.InvokeVoidAsync("repyTheme.save", IsDarkMode);
    }
}
