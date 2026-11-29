namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Future AI assistant provider contract. MVP uses deterministic C# algorithms only;
/// external AI calls are not implemented and must never bypass allergen or safety rules.
/// </summary>
public interface IAiProvider
{
    bool IsImplemented { get; }
    Task<string> SuggestAsync(string prompt, CancellationToken cancellationToken = default);
}

/// <summary>
/// Explicit MVP stub for IAiProvider (not implemented; never exposed as a working UI feature).
/// </summary>
public sealed class NotImplementedAiProvider : IAiProvider
{
    public bool IsImplemented => false;

    public Task<string> SuggestAsync(string prompt, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("AI provider is not implemented in MVP. Deterministic C# planning is used.");
}
