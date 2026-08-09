namespace BlazorRemoteValidation.Internal;

internal interface IRemoteValidationMappingRule
{
    bool TryMap(IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath);
    bool TryMap(object? sourceInstance, IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath);
}
