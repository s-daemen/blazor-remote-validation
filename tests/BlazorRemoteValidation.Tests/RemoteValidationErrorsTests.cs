using BlazorRemoteValidation.Internal;
using System.Reflection;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationErrorsTests
{
    [Fact]
    public void ApplyFailures_WhenFailuresIncludeMappedAndUnmappedPaths_RoutesMessagesToTargetFieldAndSummary()
    {
        var model = new RemoteValidationFormModel();
        var editContext = new EditContext(model);
        var component = CreateComponent(editContext);

        component.SetPathMapper(RemoteValidationMapBuilder
            .For<RemoteValidationRequest, RemoteValidationFormModel>()
            .Map(request => request.Customer.Name, form => form.DisplayName)
            .Build());

        component.ApplyFailures(new RemoteValidationRequest(),
        [
            new RemoteValidationFailure("Customer.Name", "Mapped failure"),
            new RemoteValidationFailure("Unmapped.Path", "Fallback failure"),
            new RemoteValidationFailure(null, "Summary failure")
        ]);

        Assert.Contains("Mapped failure", editContext.GetValidationMessages(new FieldIdentifier(model, nameof(RemoteValidationFormModel.DisplayName))));
        Assert.Contains("Fallback failure", editContext.GetValidationMessages(new FieldIdentifier(model, string.Empty)));
        Assert.Contains("Summary failure", editContext.GetValidationMessages(new FieldIdentifier(model, string.Empty)));
    }

    [Fact]
    public void Clear_WhenValidationMessagesExist_RemovesAllMessages()
    {
        var model = new RemoteValidationFormModel();
        var editContext = new EditContext(model);
        var component = CreateComponent(editContext);

        component.ApplyFailures(new[] { new RemoteValidationFailure("DisplayName", "Failure") });

        Assert.NotEmpty(editContext.GetValidationMessages());

        component.Clear();

        Assert.Empty(editContext.GetValidationMessages());
    }

    [Fact]
    public void ValidationRequestAndFieldChangeEvents_WhenTriggered_ClearTheMessageStore()
    {
        var model = new RemoteValidationFormModel();
        var editContext = new EditContext(model);
        var component = CreateComponent(editContext);

        component.ApplyFailures(new[] { new RemoteValidationFailure("DisplayName", "Failure") });
        Assert.NotEmpty(editContext.GetValidationMessages());

        editContext.NotifyFieldChanged(new FieldIdentifier(model, nameof(RemoteValidationFormModel.DisplayName)));
        Assert.Empty(editContext.GetValidationMessages());

        component.ApplyFailures(new[] { new RemoteValidationFailure("DisplayName", "Failure") });
        Assert.NotEmpty(editContext.GetValidationMessages());

        editContext.Validate();
        Assert.Empty(editContext.GetValidationMessages());
    }

    [Fact]
    public void ApplyFailures_WhenNoCascadingEditContextIsAvailable_ThrowsInvalidOperationException()
    {
        var component = new TestRemoteValidationErrors();

        var exception = Assert.Throws<InvalidOperationException>(() => component.ApplyFailures(new[] { new RemoteValidationFailure("DisplayName", "Failure") }));

        Assert.Contains("EditContext", exception.Message);
    }

    private static TestRemoteValidationErrors CreateComponent(EditContext editContext)
    {
        var component = new TestRemoteValidationErrors();
        component.SetCurrentEditContext(editContext);
        component.TriggerOnParametersSet();
        return component;
    }

    private sealed class TestRemoteValidationErrors : RemoteValidationErrors
    {
        public void SetPathMapper(IRemoteValidationMapper? mapper)
        {
            typeof(RemoteValidationErrors)
                .GetProperty(nameof(PathMapper), BindingFlags.Instance | BindingFlags.Public)!
                .SetValue(this, mapper);
        }

        public void SetCurrentEditContext(EditContext? editContext)
        {
            typeof(RemoteValidationErrors)
                .GetProperty("CurrentEditContext", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(this, editContext);
        }

        public void TriggerOnParametersSet() => base.OnParametersSet();
    }

    private sealed class RemoteValidationRequest
    {
        public RemoteValidationCustomer Customer { get; set; } = new();
    }

    private sealed class RemoteValidationCustomer
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class RemoteValidationFormModel
    {
        public string DisplayName { get; set; } = string.Empty;
    }
}