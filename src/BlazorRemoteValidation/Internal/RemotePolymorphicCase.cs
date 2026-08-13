namespace BlazorRemoteValidation.Internal;

internal sealed record RemotePolymorphicCase(
	Type ConcreteSourceType,
	Type ConcreteDestinationType,
	IReadOnlyList<RemoteValidationMapping> Mappings);
