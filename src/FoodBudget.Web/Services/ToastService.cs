namespace FoodBudget.Web.Services;

public enum ToastLevel
{
    Info,
    Success,
    Warning,
    Danger
}

public sealed record ToastMessage(Guid Id, string Text, ToastLevel Level, int DurationMs);

/// <summary>
/// Scoped notification bus for rendering transient UI toasts in Blazor Interactive Server.
/// Max 3 concurrent toasts; auto-dismisses after 4.5s (8s for errors).
/// </summary>
public sealed class ToastService
{
    private const int MaxVisibleToasts = 3;
    private readonly List<ToastMessage> _toasts = [];
    public IReadOnlyList<ToastMessage> Toasts => _toasts;
    public event Action? OnChanged;

    public void Show(string text, ToastLevel level = ToastLevel.Info)
    {
        var durationMs = level == ToastLevel.Danger ? 8000 : 4500;
        var toast = new ToastMessage(Guid.NewGuid(), text, level, durationMs);

        while (_toasts.Count >= MaxVisibleToasts)
        {
            _toasts.RemoveAt(0);
        }

        _toasts.Add(toast);
        OnChanged?.Invoke();
    }

    public void Dismiss(Guid id)
    {
        if (_toasts.RemoveAll(t => t.Id == id) > 0)
        {
            OnChanged?.Invoke();
        }
    }
}
