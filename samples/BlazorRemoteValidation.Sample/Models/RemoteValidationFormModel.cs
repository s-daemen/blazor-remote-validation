using System.ComponentModel.DataAnnotations;

namespace BlazorRemoteValidation.Sample.Models;

public sealed class RemoteValidationFormModel
    {
        [Required]
        public string DisplayName { get; set; } = string.Empty;

        public DeliveryMethodFormModel? DeliveryMethod { get; set; }

        public RemoteValidationAddressFormModel Address { get; set; } = new();
        public string? DeliveryMethodType
        {
            get => DeliveryMethod switch
            {
                StandardDeliveryFormModel => "Standard",
                ExpressDeliveryFormModel => "Express",
                PickupDeliveryFormModel => "Pickup",
                _ => null
            };
            set
            {
                DeliveryMethod = value switch
                {
                    "Standard" => new StandardDeliveryFormModel(),
                    "Express" => new ExpressDeliveryFormModel(),
                    "Pickup" => new PickupDeliveryFormModel(),
                    _ => null
                };
            }
        }

        public List<RemoteValidationLineFormModel> Lines { get; set; } = [];
    }

    public abstract class DeliveryMethodFormModel;

    public sealed class StandardDeliveryFormModel : DeliveryMethodFormModel
    {
        [Range(1, 30)]
        public int Days { get; set; }
    }

    public sealed class ExpressDeliveryFormModel : DeliveryMethodFormModel
    {
        [Range(1, 24)]
        public int Hours { get; set; }
    }

    public sealed class PickupDeliveryFormModel : DeliveryMethodFormModel
    {
        [Required]
        public string PickupLocation { get; set; } = string.Empty;
    }

    public sealed class RemoteValidationAddressFormModel
    {
        [Required]
        public string Street { get; set; } = string.Empty;

        [Required]
        public string City { get; set; } = string.Empty;
    }

    public sealed class RemoteValidationLineFormModel
    {
        [Required]
        public string ProductCode { get; set; } = string.Empty;

        [Range(1, 100)]
        public int Quantity { get; set; }
    }
