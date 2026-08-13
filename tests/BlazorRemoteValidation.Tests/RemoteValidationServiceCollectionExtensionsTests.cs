using Microsoft.Extensions.DependencyInjection;

namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationServiceCollectionExtensionsTests
{
    [Fact]
    public void AddRemoteValidationMapper_WhenProfileIsRegistered_RegistersTypedRuntimeMapper()
    {
        var services = new ServiceCollection();

        services.AddRemoteValidationMapper<CheckoutProfile, CheckoutRequest, CheckoutFormModel>();

        using var serviceProvider = services.BuildServiceProvider();
        var mapper = serviceProvider.GetRequiredService<IRemoteValidationMapper<CheckoutRequest, CheckoutFormModel>>();

        Assert.Equal("DisplayName", mapper.Map("Customer.Name"));
        Assert.Equal("Lines[3].ProductCode", mapper.Map("LineItems[3].Sku"));
    }

    [Fact]
    public void AddRemoteValidationMappersFromAssemblyContaining_WhenProfilesExist_RegistersAllProfiles()
    {
        var services = new ServiceCollection();

        services.AddRemoteValidationMappersFromAssemblyContaining<CheckoutProfile>();

        using var serviceProvider = services.BuildServiceProvider();
        var checkoutMapper = serviceProvider.GetRequiredService<IRemoteValidationMapper<CheckoutRequest, CheckoutFormModel>>();
        var polymorphicMapper = serviceProvider.GetRequiredService<IRemoteValidationMapper<PolymorphicCheckoutRequest, PolymorphicCheckoutForm>>();

        Assert.Equal("Address.Street", checkoutMapper.Map("ShippingAddress.Street"));
        Assert.Equal("DeliveryMethod.Hours", polymorphicMapper.Map(new PolymorphicCheckoutForm
        {
            DeliveryMethod = new ExpressDeliveryFormModel { Hours = 4 }
        }, "DeliveryMethod.Hours"));
    }

    private sealed class CheckoutProfile : IRemoteValidationMappingProfile<CheckoutRequest, CheckoutFormModel>
    {
        public void Configure(RemoteValidationMapBuilder<CheckoutRequest, CheckoutFormModel> builder)
        {
            builder.Map(request => request.Customer.Name, form => form.DisplayName);
            builder.Map(request => request.ShippingAddress.Street, form => form.Address.Street);
            builder.Map(request => request.LineItems[0].Sku, form => form.Lines[0].ProductCode);
        }
    }

    private sealed class PolymorphicProfile : IRemoteValidationMappingProfile<PolymorphicCheckoutRequest, PolymorphicCheckoutForm>
    {
        public void Configure(RemoteValidationMapBuilder<PolymorphicCheckoutRequest, PolymorphicCheckoutForm> builder)
        {
            builder.MapPolymorphic(request => request.DeliveryMethod, form => form.DeliveryMethod, configure =>
            {
                configure.Map<StandardDelivery, StandardDeliveryFormModel>()
                    .Map(request => request.Days, form => form.Days);

                configure.Map<ExpressDelivery, ExpressDeliveryFormModel>()
                    .Map(request => request.Hours, form => form.Hours);
            });
        }
    }

    public sealed class CheckoutRequest
    {
        public CheckoutCustomer Customer { get; set; } = new();
        public CheckoutAddress ShippingAddress { get; set; } = new();
        public List<CheckoutLineItem> LineItems { get; set; } = [];
    }

    public sealed class CheckoutCustomer
    {
        public string Name { get; set; } = string.Empty;
    }

    public sealed class CheckoutAddress
    {
        public string Street { get; set; } = string.Empty;
    }

    public sealed class CheckoutLineItem
    {
        public string Sku { get; set; } = string.Empty;
    }

    public sealed class CheckoutFormModel
    {
        public string DisplayName { get; set; } = string.Empty;
        public CheckoutAddressForm Address { get; set; } = new();
        public List<CheckoutLineForm> Lines { get; set; } = [];
    }

    public sealed class CheckoutAddressForm
    {
        public string Street { get; set; } = string.Empty;
    }

    public sealed class CheckoutLineForm
    {
        public string ProductCode { get; set; } = string.Empty;
    }

    public sealed class PolymorphicCheckoutRequest
    {
        public DeliveryMethod DeliveryMethod { get; set; } = default!;
    }

    public sealed class PolymorphicCheckoutForm
    {
        public DeliveryMethodForm DeliveryMethod { get; set; } = default!;
    }

    public abstract class DeliveryMethod;

    public sealed class StandardDelivery : DeliveryMethod
    {
        public int Days { get; set; }
    }

    public sealed class ExpressDelivery : DeliveryMethod
    {
        public int Hours { get; set; }
    }

    public abstract class DeliveryMethodForm;

    public sealed class StandardDeliveryFormModel : DeliveryMethodForm
    {
        public int Days { get; set; }
    }

    public sealed class ExpressDeliveryFormModel : DeliveryMethodForm
    {
        public int Hours { get; set; }
    }
}
