namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationMapBuilderTests
{
    private readonly IRemoteValidationMapper<CheckoutRequest, CheckoutFormModel> _mapper = RemoteValidationMapBuilder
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
    public void For_maps_base_and_derived_properties_with_shared_mapper()
    {
        var mapper = RemoteValidationMapBuilder
            .For<CheckoutRequest, CheckoutFormModel>()
            .Map(request => request.Customer.Name, form => form.DisplayName)
            .For<DiscountedCheckoutRequest>()
            .Map(request => request.DiscountCode, form => form.PromoCode)
            .Build();

        Assert.Equal("DisplayName", mapper.Map("Customer.Name"));
        Assert.Equal("PromoCode", mapper.Map("DiscountCode"));
    }

    [Fact]
    public void For_allows_chaining_back_and_forth_between_types()
    {
        var mapper = RemoteValidationMapBuilder
            .For<CheckoutRequest, CheckoutFormModel>()
            .Map(request => request.ShippingAddress.Street, form => form.Address.Street)
            .For<DiscountedCheckoutRequest>()
            .Map(request => request.DiscountCode, form => form.PromoCode)
            .Build();

        Assert.Equal("Address.Street", mapper.Map("ShippingAddress.Street"));
        Assert.Equal("PromoCode", mapper.Map("DiscountCode"));
        Assert.Null(mapper.Map("Unmapped"));
    }

    [Fact]
    public void Maps_polymorphic_contact_paths_to_their_matching_sub_type_mappers()
    {
        var mapper = RemoteValidationMapBuilder
            .For<PolymorphicCheckoutRequest, PolymorphicCheckoutForm>()
            .MapPolymorphic(request => request.Contact, form => form.Contact, poly =>
            {
                poly.Map<Organisation, OrganisationVm>()
                    .Map(x => x.Name, x => x.OrganisationName)
                    .Map(x => x.VatNumber, x => x.VatNumber);

                poly.Map<Person, PersonVm>()
                    .Map(x => x.FirstName, x => x.FirstName)
                    .Map(x => x.LastName, x => x.LastName);
            })
            .Build();

        Assert.Equal("Contact.OrganisationName", mapper.Map(new PolymorphicCheckoutRequest { Contact = new Organisation() }, "Contact.Name"));
        Assert.Equal("Contact.VatNumber", mapper.Map(new PolymorphicCheckoutRequest { Contact = new Organisation() }, "Contact.VatNumber"));
        Assert.Equal("Contact.FirstName", mapper.Map(new PolymorphicCheckoutRequest { Contact = new Person() }, "Contact.FirstName"));
        Assert.Equal("Contact.LastName", mapper.Map(new PolymorphicCheckoutRequest { Contact = new Person() }, "Contact.LastName"));
    }

    [Fact]
    public void Returns_false_when_the_remote_property_prefix_does_not_match()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutRequest { Contact = new Organisation() }, "Other.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void Returns_false_when_the_source_instance_is_not_of_the_expected_type()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new object(), "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void Returns_false_when_the_polymorphic_property_value_is_null()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutRequest(), "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void Returns_false_when_no_polymorphic_case_matches_the_runtime_type()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutRequest { Contact = new Person() }, "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void Returns_false_when_no_mapping_in_the_matching_case_matches_the_remainder()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutRequest { Contact = new Organisation() }, "Contact.Postcode", out var fieldPath));
        Assert.Null(fieldPath);
    }

    private static IRemoteValidationMapper<PolymorphicCheckoutRequest, PolymorphicCheckoutForm> CreatePolymorphicMapper()
        => RemoteValidationMapBuilder
            .For<PolymorphicCheckoutRequest, PolymorphicCheckoutForm>()
            .MapPolymorphic(request => request.Contact, form => form.Contact, poly =>
            {
                poly.Map<Organisation, OrganisationVm>()
                    .Map(x => x.Name, x => x.OrganisationName);
            })
            .Build();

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

    private sealed class PolymorphicCheckoutRequest
    {
        public Contact? Contact { get; set; }
    }

    private sealed class PolymorphicCheckoutForm
    {
        public ContactVm? Contact { get; set; }
    }

    private abstract class Contact;
    private sealed class Organisation : Contact
    {
        public string Name { get; set; } = string.Empty;
        public string VatNumber { get; set; } = string.Empty;
    }

    private sealed class Person : Contact
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }

    private abstract class ContactVm;
    private sealed class OrganisationVm : ContactVm
    {
        public string OrganisationName { get; set; } = string.Empty;
        public string VatNumber { get; set; } = string.Empty;
    }

    private sealed class PersonVm : ContactVm
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }
}
