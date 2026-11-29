namespace FoodBudget.Web.Services;

public enum ToastLevel
{
    Info,
    Success,
    Warning,
    Danger
}

public sealed record ToastMessage(Guid Id, string Text, ToastLevel Level);

/// <summary>
/// Scoped notification bus for rendering transient UI toasts in Blazor Interactive Server.
/// </summary>
public sealed class ToastService
{
    private readonly List<ToastMessage> _toasts = [];
    public IReadOnlyList<ToastMessage> Toasts => _toasts;
    public event Action? OnChanged;

    public void Show(string text, ToastLevel level = ToastLevel.Info)
    {
        var toast = new ToastMessage(Guid.NewGuid(), text, level);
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
