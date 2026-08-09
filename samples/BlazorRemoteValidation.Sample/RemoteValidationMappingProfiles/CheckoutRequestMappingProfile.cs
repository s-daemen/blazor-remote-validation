using BlazorRemoteValidation.Sample.Dtos;
using BlazorRemoteValidation.Sample.Models;

namespace BlazorRemoteValidation.Sample.RemoteValidationMappingProfiles;

public sealed class CheckoutRequestMappingProfile : IRemoteValidationMappingProfile<CheckoutRequest, RemoteValidationFormModel>
{
    public void Configure(RemoteValidationMapBuilder<CheckoutRequest, RemoteValidationFormModel> builder)
    {
        builder.Map(request => request.Customer.Name, form => form.DisplayName);
        builder.Map(request => request.ShippingAddress.Street, form => form.Address.Street);
        builder.Map(request => request.ShippingAddress.City, form => form.Address.City);
        builder.Map(request => request.LineItems[0].Sku, form => form.Lines[0].ProductCode);
        builder.Map(request => request.LineItems[0].Quantity, form => form.Lines[0].Quantity);

        builder.MapPolymorphic(request => request.DeliveryMethod, form => form.DeliveryMethod, poly =>
        {
            poly.Map<StandardDelivery, StandardDeliveryFormModel>()
                .Map(request => request.Days, form => form.Days);

            poly.Map<ExpressDelivery, ExpressDeliveryFormModel>()
                .Map(request => request.Hours, form => form.Hours);
            
            poly.Map<PickupDelivery, PickupDeliveryFormModel>()
                .Map(request => request.Location, form => form.PickupLocation);
        });
    }
}