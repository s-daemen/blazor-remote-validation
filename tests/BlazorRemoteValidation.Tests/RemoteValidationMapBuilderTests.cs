namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationMapBuilderTests
{
    private readonly IRemoteValidationMapper _mapper = RemoteValidationMapBuilder
        .For<CheckoutRequest, CheckoutFormModel>()
        .Map(request => request.Customer.Name, form => form.DisplayName)
        .Map(request => request.ShippingAddress.Street, form => form.Address.Street)
        .Map(request => request.LineItems[0].Sku, form => form.Lines[0].ProductCode)
        .Map("LineItems[*].Quantity", "Lines[*].Quantity")
        .Build();

    [Fact]
    public void Maps_regular_and_nested_properties()
    {
        Assert.Equal("DisplayName", _mapper.Map("Customer.Name"));
        Assert.Equal("Address.Street", _mapper.Map("ShippingAddress.Street"));
    }

    [Fact]
    public void Maps_collection_indices_from_expression_templates()
    {
        Assert.Equal("Lines[3].ProductCode", _mapper.Map("LineItems[3].Sku"));
    }

    [Fact]
    public void Maps_collection_quantity_indices_from_expression_templates()
    {
        Assert.Equal("Lines[5].Quantity", _mapper.Map("LineItems[5].Quantity"));
    }

    [Fact]
    public void Maps_collection_indices_from_raw_wildcard_templates_after_normalizing_path_tokens()
    {
        Assert.Equal("Lines[7].Quantity", _mapper.Map("LineItems.[7].Quantity"));
    }

    [Fact]
    public void Returns_null_for_unmapped_paths()
    {
        Assert.Null(_mapper.Map("ShippingAddress.Postcode"));
    }

    [Fact]
    public void ForDerived_maps_base_and_derived_properties_with_shared_mapper()
    {
        var mapper = RemoteValidationMapBuilder
            .For<CheckoutRequest, CheckoutFormModel>()
            .Map(request => request.Customer.Name, form => form.DisplayName)
            .ForDerived<DiscountedCheckoutRequest>()
            .Map(request => request.DiscountCode, form => form.PromoCode)
            .Build();

        Assert.Equal("DisplayName", mapper.Map("Customer.Name"));
        Assert.Equal("PromoCode", mapper.Map("DiscountCode"));
    }

    [Fact]
    public void ForDerived_allows_chaining_back_and_forth_between_types()
    {
        var mapper = RemoteValidationMapBuilder
            .For<CheckoutRequest, CheckoutFormModel>()
            .Map(request => request.ShippingAddress.Street, form => form.Address.Street)
            .ForDerived<DiscountedCheckoutRequest>()
            .Map(request => request.DiscountCode, form => form.PromoCode)
            .Build();

        Assert.Equal("Address.Street", mapper.Map("ShippingAddress.Street"));
        Assert.Equal("PromoCode", mapper.Map("DiscountCode"));
        Assert.Null(mapper.Map("Unmapped"));
    }

    private sealed class DiscountedCheckoutRequest : CheckoutRequest
    {
        public string DiscountCode { get; set; } = string.Empty;
    }

    private class CheckoutRequest
    {
        public CheckoutCustomer Customer { get; set; } = new();
        public CheckoutAddress ShippingAddress { get; set; } = new();
        public List<CheckoutLineItem> LineItems { get; set; } = [];
    }

    private sealed class CheckoutCustomer
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class CheckoutAddress
    {
        public string Street { get; set; } = string.Empty;
    }

    private sealed class CheckoutLineItem
    {
        public string Sku { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    private sealed class CheckoutFormModel
    {
        public string DisplayName { get; set; } = string.Empty;
        public string PromoCode { get; set; } = string.Empty;
        public CheckoutFormAddress Address { get; set; } = new();
        public List<CheckoutFormLine> Lines { get; set; } = [];
    }

    private sealed class CheckoutFormAddress
    {
        public string Street { get; set; } = string.Empty;
    }

    private sealed class CheckoutFormLine
    {
        public string ProductCode { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}
