namespace BlazorRemoteValidation.Internal;

internal sealed class RemotePolymorphicMappingRule<TSource, TDestination, TSourceProperty, TDestinationProperty>(
    IReadOnlyList<RemoteValidationPathSegment> sourcePropertySegments,
    IReadOnlyList<RemoteValidationPathSegment> destinationPropertySegments,
    Func<TSource, TSourceProperty> sourcePropertyAccessor,
    IReadOnlyList<RemotePolymorphicCase> cases) : IRemoteValidationMappingRule
{
    public bool TryMap(IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
        => TryMap(null, propertyPath, out fieldPath);

    public bool TryMap(object? sourceInstance, IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
    {
        if (!RemoteValidationPath.TryMatchPrefix(sourcePropertySegments, propertyPath, out var prefixCapturedIndices, out var remainderSegments))
        {
            fieldPath = null;
            return false;
        }

        if (sourceInstance is not TSource typedSource)
        {
            fieldPath = null;
            return false;
        }

        var sourcePropertyValue = sourcePropertyAccessor(typedSource);
        if (sourcePropertyValue is null)
        {
            fieldPath = null;
            return false;
        }

        var concreteType = sourcePropertyValue.GetType();
        foreach (var @case in cases)
        {
            if (!@case.ConcreteSourceType.IsAssignableFrom(concreteType))
            {
                continue;
            }

            foreach (var mapping in @case.Mappings)
            {
                if (!RemoteValidationPath.TryMatch(mapping.SourceSegments, remainderSegments, out var caseCapturedIndices))
                {
                    continue;
                }

                var fullDestinationSegments = destinationPropertySegments.Concat(mapping.DestinationSegments).ToArray();
                var combinedCapturedIndices = prefixCapturedIndices.Concat(caseCapturedIndices).ToArray();
                fieldPath = RemoteValidationPath.Format(fullDestinationSegments, combinedCapturedIndices);
                return true;
            }
        }

        fieldPath = null;
        return false;
    }
}
