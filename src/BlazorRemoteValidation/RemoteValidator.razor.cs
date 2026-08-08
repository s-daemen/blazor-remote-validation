using BlazorRemoteValidation.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation;

public class RemoteValidator : ComponentBase, IDisposable
{
    private EditContext? _editContext;
    private ValidationMessageStore? _messageStore;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    [Parameter]
    public IRemoteValidationMapper? Mapper { get; set; }

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(CurrentEditContext);

        if (ReferenceEquals(CurrentEditContext, _editContext))
        {
            return;
        }

        DetachValidationState();

        _editContext = CurrentEditContext;
        _messageStore = new ValidationMessageStore(_editContext);
        _editContext.OnValidationRequested += HandleValidationRequested;
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    public void ClearErrors()
    {
        if (_messageStore is null || _editContext is null)
        {
            return;
        }

        _messageStore.Clear();
        _editContext.NotifyValidationStateChanged();
    }

    public void DisplayErrors<TObject>(TObject request, IEnumerable<RemoteValidationFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(failures);

        if (_messageStore is null || _editContext is null)
        {
            throw new InvalidOperationException($"{nameof(RemoteValidator)} requires a cascading {nameof(EditContext)}.");
        }

        _messageStore.Clear();

        foreach (var failure in failures)
        {
            var fieldIdentifier = TryResolveField(request, failure.PropertyPath, out var resolvedField)
                ? resolvedField
                : new FieldIdentifier(_editContext.Model, string.Empty);

            _messageStore.Add(fieldIdentifier, failure.ErrorMessage);
        }

        _editContext.NotifyValidationStateChanged();
    }
    public void DisplayErrors(IEnumerable<RemoteValidationFailure> failures)
    {
        DisplayErrors<object>(null!, failures);
    }

    private bool TryResolveField<TObject>(TObject request, string? remotePath, out FieldIdentifier fieldIdentifier)
    {
        fieldIdentifier = default;

        if (_editContext is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(remotePath))
        {
            return false;
        }

        var candidatePath = Mapper?.Map(request, remotePath) ?? remotePath;
        return RemoteValidationFieldIdentifierFactory.TryCreate(_editContext.Model, candidatePath, out fieldIdentifier);
    }

    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        _messageStore?.Clear();
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        _messageStore?.Clear(e.FieldIdentifier);
    }

    private void DetachValidationState()
    {
        if (_editContext is not null)
        {
            _editContext.OnValidationRequested -= HandleValidationRequested;
            _editContext.OnFieldChanged -= HandleFieldChanged;
        }

        _messageStore = null;
        _editContext = null;
    }

    public void Dispose()
    {
        DetachValidationState();
        GC.SuppressFinalize(this);
    }
}
