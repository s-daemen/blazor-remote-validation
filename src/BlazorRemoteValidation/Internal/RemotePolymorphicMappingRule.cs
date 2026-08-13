namespace BlazorRemoteValidation.Internal;

internal sealed class RemotePolymorphicMappingRule<TSource, TDestination, TSourceProperty, TDestinationProperty>(
    IReadOnlyList<RemoteValidationPathSegment> sourcePropertySegments,
    IReadOnlyList<RemoteValidationPathSegment> destinationPropertySegments,
    Func<TDestination, TDestinationProperty> destinationPropertyAccessor,
    IReadOnlyList<RemotePolymorphicCase> cases) : IRemoteValidationMappingRule
{
    public bool TryMap(IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
        => TryMap(null, propertyPath, out fieldPath);

    public bool TryMap(object? destinationInstance, IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath)
    {
        if (!RemoteValidationPath.TryMatchPrefix(sourcePropertySegments, propertyPath, out var prefixCapturedIndices, out var remainderSegments))
        {
            fieldPath = null;
            return false;
        }

        if (destinationInstance is not TDestination typedDestination)
        {
            fieldPath = null;
            return false;
        }

        var destinationPropertyValue = destinationPropertyAccessor(typedDestination);
        if (destinationPropertyValue is null)
        {
            fieldPath = null;
            return false;
        }

        var concreteDestinationType = destinationPropertyValue.GetType();
        foreach (var @case in cases)
        {
            if (!@case.ConcreteDestinationType.IsAssignableFrom(concreteDestinationType))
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
