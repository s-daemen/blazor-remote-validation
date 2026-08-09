namespace BlazorRemoteValidation.Internal;

internal sealed record RemotePolymorphicCase(Type ConcreteSourceType, IReadOnlyList<RemoteValidationMapping> Mappings);
