using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace FoodBudget.Web.Localization;

/// <summary>
/// Validates EditContext using DataAnnotations and translates resource-key error messages via <see cref="IStringLocalizer{SharedResource}"/>.
/// </summary>
public sealed class LocalizedDataAnnotationsValidator : ComponentBase, IDisposable
{
    private ValidationMessageStore? _messages;
    private EditContext? _previousEditContext;

    [CascadingParameter]
    private EditContext CurrentEditContext { get; set; } = default!;

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected override void OnInitialized()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException($"{nameof(LocalizedDataAnnotationsValidator)} requires a cascading parameter of type {nameof(EditContext)}.");
        }

        _messages = new ValidationMessageStore(CurrentEditContext);
        CurrentEditContext.OnValidationRequested += OnValidationRequested;
        CurrentEditContext.OnFieldChanged += OnFieldChanged;
        _previousEditContext = CurrentEditContext;
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        if (_messages is null) return;
        _messages.Clear();

        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(CurrentEditContext.Model);
        Validator.TryValidateObject(CurrentEditContext.Model, validationContext, validationResults, validateAllProperties: true);

        foreach (var result in validationResults)
        {
            var text = LocalizeMessage(result.ErrorMessage);
            if (result.MemberNames.Any())
            {
                foreach (var member in result.MemberNames)
                {
                    _messages.Add(CurrentEditContext.Field(member), text);
                }
            }
            else
            {
                _messages.Add(new FieldIdentifier(CurrentEditContext.Model, string.Empty), text);
            }
        }

        CurrentEditContext.NotifyValidationStateChanged();
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        if (_messages is null) return;
        _messages.Clear(e.FieldIdentifier);

        var property = e.FieldIdentifier.Model.GetType().GetProperty(e.FieldIdentifier.FieldName);
        if (property is null) return;

        var value = property.GetValue(e.FieldIdentifier.Model);
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(e.FieldIdentifier.Model) { MemberName = e.FieldIdentifier.FieldName };
        Validator.TryValidateProperty(value, validationContext, validationResults);

        foreach (var result in validationResults)
        {
            _messages.Add(e.FieldIdentifier, LocalizeMessage(result.ErrorMessage));
        }

        CurrentEditContext.NotifyValidationStateChanged();
    }

    private string LocalizeMessage(string? keyOrMessage)
    {
        if (string.IsNullOrWhiteSpace(keyOrMessage))
        {
            return Localizer["Validation_Required"];
        }

        var localized = Localizer[keyOrMessage];
        return localized.ResourceNotFound ? keyOrMessage : localized.Value;
    }

    public void Dispose()
    {
        if (_previousEditContext is not null)
        {
            _previousEditContext.OnValidationRequested -= OnValidationRequested;
            _previousEditContext.OnFieldChanged -= OnFieldChanged;
        }
    }
}
