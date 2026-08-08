using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation;

internal sealed class RemoteValidationMappingRule(
    IReadOnlyList<RemoteValidationPathSegment> sourceSegments,
    IReadOnlyList<RemoteValidationPathSegment> destinationSegments) : IRemoteValidationMappingRule
{
    public bool TryMap(IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
        => TryMap(null, propertyPath, out fieldPath);

    public bool TryMap(object? sourceInstance, IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
    {
        if (!RemoteValidationPath.TryMatch(sourceSegments, propertyPath, out var capturedIndices))
        {
            fieldPath = null;
            return false;
        }

        fieldPath = RemoteValidationPath.Format(destinationSegments, capturedIndices);
        return true;
    }
}
