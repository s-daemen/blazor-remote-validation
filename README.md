# Blazor Remote Validation

Blazor Remote Validation is a small Blazor-focused helper library for translating remote validation failures from server-side property paths into UI field identifiers.

> This library is not intended for production use. It serves a very niche use case: applications where the client has access to the application’s C# DTOs and can map remote property paths to form field paths directly.

## What it does

The library helps bridge the gap between:

- server-side validation errors expressed against DTO properties, and
- Blazor form field names or component identifiers used in the UI.

It is especially useful when validation messages are emitted from a remote model and you want to surface them against the correct form field without duplicating error handling logic in the UI.

## Key concepts

- `IRemoteValidationMapper` translates remote property paths into UI field paths.
- Mapping definitions are created with `RemoteValidationMapBuilder`.
- Profiles implement `IRemoteValidationMappingProfile<TSource, TDestination>`.
- Polymorphic mappings are supported via `MapPolymorphic(...)` for scenarios where the destination shape depends on the runtime type of the source property.

## Sample usage

The repository includes a sample Blazor app under the `samples/BlazorRemoteValidation.Sample` folder that demonstrates a minimal setup.

### Example: defining a mapping profile

```csharp
public sealed class CheckoutRequestMappingProfile
    : IRemoteValidationMappingProfile<CheckoutRequest, RemoteValidationFormModel>
{
    public void Configure(RemoteValidationMapBuilder<CheckoutRequest, RemoteValidationFormModel> builder)
    {
        builder.Map(request => request.Customer.Name, form => form.DisplayName);
        builder.Map(request => request.ShippingAddress.City, form => form.Address.City);
        builder.Map(request => request.LineItems[0].Sku, form => form.Lines[0].ProductCode);
    }
}
```

### Example: registering the mapper

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRemoteValidationMapper<CheckoutRequestMappingProfile, CheckoutRequest, RemoteValidationFormModel>();
```

### Example: alternative APIs

```csharp
var builder = new RemoteValidationMapBuilder<CheckoutRequest, RemoteValidationFormModel>();

// Typed expression-based mappings
builder.Map(request => request.Customer.Name, form => form.DisplayName);
builder.Map(request => request.ShippingAddress.City, form => form.Address.City);
builder.Map(request => request.LineItems[0].Sku, form => form.Lines[0].ProductCode);

// String-based mappings
builder.Map("Customer.Name", "DisplayName");
builder.Map("ShippingAddress.City", "Address.City");
builder.Map("LineItems[0].Sku", "Lines[0].ProductCode");
```

### Example: using it in a Blazor form

```razor
<EditForm EditContext="editContext">
    <RemoteValidationErrors EditContext="editContext" PathMapper="mapper" />
</EditForm>
```

## Building and running

Build the solution:

```bash
dotnet build BlazorRemoteValidation.slnx
```

Run the sample app:

```bash
dotnet run --project samples/BlazorRemoteValidation.Sample/BlazorRemoteValidation.Sample.csproj
```

Run the tests:

```bash
dotnet test BlazorRemoteValidation.slnx
```

## Repository layout

- `src/BlazorRemoteValidation` – the library implementation
- `tests/BlazorRemoteValidation.Tests` – xUnit test coverage
- `samples/BlazorRemoteValidation.Sample` – a small example Blazor application

## Notes

This project is intentionally narrow in scope. It is best suited for experiments, internal apps, or advanced UI scenarios where the DTO shape is available on the client and the mapping behavior is known ahead of time.
