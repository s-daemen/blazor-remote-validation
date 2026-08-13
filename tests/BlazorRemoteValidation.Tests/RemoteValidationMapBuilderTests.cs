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
    public void Map_WhenPropertiesAreRegularAndNested_ReturnsMappedFieldPaths()
    {
        Assert.Equal("DisplayName", _mapper.Map("Customer.Name"));
        Assert.Equal("Address.Street", _mapper.Map("ShippingAddress.Street"));
    }

    [Fact]
    public void Map_WhenUsingExpressionTemplatesForCollectionIndices_ReturnsMappedFieldPath()
    {
        Assert.Equal("Lines[3].ProductCode", _mapper.Map("LineItems[3].Sku"));
    }

    [Fact]
    public void Map_WhenUsingExpressionTemplatesForCollectionQuantityIndices_ReturnsMappedFieldPath()
    {
        Assert.Equal("Lines[5].Quantity", _mapper.Map("LineItems[5].Quantity"));
    }

    [Fact]
    public void Map_WhenUsingRawWildcardTemplatesAfterNormalizingPathTokens_ReturnsMappedFieldPath()
    {
        Assert.Equal("Lines[7].Quantity", _mapper.Map("LineItems.[7].Quantity"));
    }

    [Fact]
    public void Map_WhenPathIsUnmapped_ReturnsNull()
    {
        Assert.Null(_mapper.Map("ShippingAddress.Postcode"));
    }

    [Fact]
    public void For_WhenMappingBaseAndDerivedPropertiesWithSharedMapper_MapsBothPaths()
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
    public void For_WhenChainingBackAndForthBetweenTypes_MapsCurrentTypeAndReturnsNullForUnmappedPath()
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
    public void Map_WhenUsingPolymorphicContactPaths_ReturnsExpectedFieldPaths()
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

        Assert.Equal("Contact.OrganisationName", mapper.Map(new PolymorphicCheckoutForm { Contact = new OrganisationVm() }, "Contact.Name"));
        Assert.Equal("Contact.VatNumber", mapper.Map(new PolymorphicCheckoutForm { Contact = new OrganisationVm() }, "Contact.VatNumber"));
        Assert.Equal("Contact.FirstName", mapper.Map(new PolymorphicCheckoutForm { Contact = new PersonVm() }, "Contact.FirstName"));
        Assert.Equal("Contact.LastName", mapper.Map(new PolymorphicCheckoutForm { Contact = new PersonVm() }, "Contact.LastName"));
    }

    [Fact]
    public void Map_WhenPolymorphicCasesMapSameRemotePath_UsesDestinationRuntimeType()
    {
        var mapper = RemoteValidationMapBuilder
            .For<PolymorphicCheckoutRequest, PolymorphicCheckoutForm>()
            .MapPolymorphic(request => request.Contact, form => form.Contact, poly =>
            {
                poly.Map<Organisation, OrganisationVm>()
                    .Map(x => x.Name, x => x.OrganisationName);

                poly.Map<Person, PersonVm>()
                    .Map(x => x.Name, x => x.PersonName);
            })
            .Build();

        Assert.Equal("Contact.OrganisationName", mapper.Map(new PolymorphicCheckoutForm { Contact = new OrganisationVm() }, "Contact.Name"));
        Assert.Equal("Contact.PersonName", mapper.Map(new PolymorphicCheckoutForm { Contact = new PersonVm() }, "Contact.Name"));
    }

    [Fact]
    public void TryMap_WhenRemotePropertyPrefixDoesNotMatch_ReturnsFalse()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutForm { Contact = new OrganisationVm() }, "Other.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void TryMap_WhenDestinationInstanceIsNotExpectedType_ReturnsFalse()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new object(), "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void TryMap_WhenPolymorphicDestinationPropertyValueIsNull_ReturnsFalse()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutForm(), "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void TryMap_WhenNoPolymorphicCaseMatchesDestinationRuntimeType_ReturnsFalse()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutForm { Contact = new PersonVm() }, "Contact.Name", out var fieldPath));
        Assert.Null(fieldPath);
    }

    [Fact]
    public void TryMap_WhenNoMappingInMatchingCaseMatchesRemainder_ReturnsFalse()
    {
        var mapper = CreatePolymorphicMapper();

        Assert.False(mapper.TryMap(new PolymorphicCheckoutForm { Contact = new OrganisationVm() }, "Contact.Postcode", out var fieldPath));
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
        public string Name { get; set; } = string.Empty;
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
        public string PersonName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }
}
