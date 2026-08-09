using BlazorRemoteValidation.Internal;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationFieldIdentifierFactoryTests
{
    [Fact]
    public void TryCreate_resolves_nested_list_paths_to_the_leaf_field()
    {
        var model = new FieldIdentifierModel
        {
            Customer = new CustomerModel
            {
                Addresses =
                [
                    new AddressModel { Street = "A" },
                    new AddressModel { Street = "B" }
                ]
            }
        };

        Assert.True(RemoteValidationFieldIdentifierFactory.TryCreate(model, "Customer.Addresses[1].Street", out var fieldIdentifier));
        Assert.Same(model.Customer.Addresses[1], fieldIdentifier.Model);
        Assert.Equal(nameof(AddressModel.Street), fieldIdentifier.FieldName);
    }

    [Fact]
    public void TryCreate_returns_false_when_an_intermediate_value_is_null()
    {
        var model = new FieldIdentifierModel();

        Assert.False(RemoteValidationFieldIdentifierFactory.TryCreate(model, "Customer.Addresses[0].Street", out _));
    }

    [Theory]
    [InlineData("Customer.Addresses[3].Street")]
    [InlineData("Customer.Addresses[0]")]
    public void TryCreate_returns_false_for_unresolvable_or_terminal_non_property_paths(string fieldPath)
    {
        var model = new FieldIdentifierModel
        {
            Customer = new CustomerModel { Addresses = [new AddressModel { Street = "A" }] }
        };

        Assert.False(RemoteValidationFieldIdentifierFactory.TryCreate(model, fieldPath, out _));
    }

    [Fact]
    public void TryCreate_propagates_invalid_path_formats()
    {
        var model = new FieldIdentifierModel();

        Assert.Throws<FormatException>(() => RemoteValidationFieldIdentifierFactory.TryCreate(model, "Customer.Addresses[", out _));
    }

    private sealed class FieldIdentifierModel
    {
        public CustomerModel? Customer { get; set; }
    }

    private sealed class CustomerModel
    {
        public List<AddressModel> Addresses { get; set; } = [];
    }

    private sealed class AddressModel
    {
        public string Street { get; set; } = string.Empty;
    }
}