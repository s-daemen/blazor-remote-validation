using BlazorRemoteValidation.Internal;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationFieldIdentifierFactoryTests
{
    [Fact]
    public void TryCreate_WhenPathTargetsNestedListLeaf_ReturnsFieldIdentifier()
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
    public void TryCreate_WhenIntermediateValueIsNull_ReturnsFalse()
    {
        var model = new FieldIdentifierModel();

        Assert.False(RemoteValidationFieldIdentifierFactory.TryCreate(model, "Customer.Addresses[0].Street", out _));
    }

    [Theory]
    [InlineData("Customer.Addresses[3].Street")]
    [InlineData("Customer.Addresses[0]")]
    public void TryCreate_WhenPathIsUnresolvableOrTerminalNonProperty_ReturnsFalse(string fieldPath)
    {
        var model = new FieldIdentifierModel
        {
            Customer = new CustomerModel { Addresses = [new AddressModel { Street = "A" }] }
        };

        Assert.False(RemoteValidationFieldIdentifierFactory.TryCreate(model, fieldPath, out _));
    }

    [Fact]
    public void TryCreate_WhenPathFormatIsInvalid_ThrowsFormatException()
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