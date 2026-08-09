# Copilot instructions for blazor-remote-validation

## Build, test, and run
- Build the solution:
  - `dotnet build BlazorRemoteValidation.slnx`
- Run the full test suite:
  - `dotnet test BlazorRemoteValidation.slnx`
- Run a single test (example):
  - `dotnet test tests/BlazorRemoteValidation.Tests/BlazorRemoteValidation.Tests.csproj --filter "FullyQualifiedName~RemoteValidationMapBuilderTests.Maps_regular_and_nested_properties"`
- Run the sample app:
  - `dotnet run --project samples/BlazorRemoteValidation.Sample/BlazorRemoteValidation.Sample.csproj`
- No dedicated lint target or formatter script is configured in this repository.

## Architecture at a glance
- The library lives in `src/BlazorRemoteValidation` and is a small Blazor-focused mapper layer rather than a full validation framework.
- `IRemoteValidationMapper` is the public abstraction for translating remote property paths (for example `Customer.Name`) into UI field paths (for example `DisplayName`). Implementations are built from mapping profiles.
- Mapping definitions are created with `RemoteValidationMapBuilder` and profiles implement `IRemoteValidationMappingProfile<TSource, TDestination>`. Register them with `AddRemoteValidationMapper<Profile, TSource, TDestination>()` or `AddRemoteValidationMappersFromAssemblyContaining<TMarker>()`.
- `RemoteValidationErrors` is the Blazor component that consumes an `EditContext` and applies translated failures to the validation store. It expects a cascading `EditContext` and an optional `PathMapper` to resolve remote paths to UI field identifiers.
- Path matching is handled by the internal `RemoteValidationPath` helper, which understands dotted paths, indexers, and wildcard indices. This matters whenever you change mapping logic or add tests.
- Polymorphic mappings are a first-class feature: `MapPolymorphic(...)` routes one remote property to different destination mappings based on the runtime type of a property on the source model.

## Project layout and conventions
- `src/BlazorRemoteValidation` contains the library itself, including public APIs and the internal path/mapping infrastructure.
- `tests/BlazorRemoteValidation.Tests` contains xUnit coverage for builder behavior, dependency injection registration, and polymorphic mapping.
- `samples/BlazorRemoteValidation.Sample` is the best place to inspect real usage in a Blazor app. The sample registers a profile in `Program.cs` and uses `RemoteValidationErrors` on a form page.
- Keep changes compatible with `net10.0` and Blazor component APIs. The projects use implicit usings and nullable reference types.
- Prefer expression-based mappings (`request => request.Customer.Name`) when possible; raw string paths are supported too, but expression-based mappings are easier to refactor and are used throughout the tests.
- When changing mapping behavior, update or add tests in `tests/BlazorRemoteValidation.Tests`, and if the change affects the public experience, verify the sample page still behaves as expected.
- Follow the existing naming style: `RemoteValidation*` and `RemotePolymorphic*` types, and keep new public APIs aligned with the current builder/profile pattern instead of introducing a different configuration style.

## Prompting
- When asking Copilot to generate code, use the "grill-me" skill if there are any assumptions or uncertainties about the prompt.