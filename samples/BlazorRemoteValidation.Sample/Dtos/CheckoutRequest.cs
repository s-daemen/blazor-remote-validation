namespace BlazorRemoteValidation.Sample.Dtos;

public sealed class CheckoutRequest
{
    public CheckoutCustomer Customer { get; set; } = new();

    public CheckoutAddress ShippingAddress { get; set; } = new();

    public DeliveryMethod? DeliveryMethod { get; set; }

    public List<CheckoutLineItem> LineItems { get; set; } = [];
}

public sealed class CheckoutCustomer
{
    public string Name { get; set; } = string.Empty;
}

public sealed class CheckoutAddress
{
    public string Street { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;
}

public sealed class CheckoutLineItem
{
    public string Sku { get; set; } = string.Empty;

    public int Quantity { get; set; }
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

public sealed class PickupDelivery : DeliveryMethod
{
    public string Location { get; set; } = string.Empty;
}