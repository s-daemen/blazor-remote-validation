using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation;

public sealed class RemotePolymorphicMapBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty>
{
    private readonly List<Func<RemotePolymorphicCase>> _cases = [];
    private readonly IReadOnlyList<RemoteValidationPathSegment> _sourcePropertySegments;
    private readonly IReadOnlyList<RemoteValidationPathSegment> _destinationPropertySegments;
    private readonly Func<TDestination, TDestinationProperty> _destinationPropertyAccessor;

    internal RemotePolymorphicMapBuilder(
        IReadOnlyList<RemoteValidationPathSegment> sourcePropertySegments,
        IReadOnlyList<RemoteValidationPathSegment> destinationPropertySegments,
        Func<TDestination, TDestinationProperty> destinationPropertyAccessor)
    {
        _sourcePropertySegments = sourcePropertySegments;
        _destinationPropertySegments = destinationPropertySegments;
        _destinationPropertyAccessor = destinationPropertyAccessor;
    }

    public RemotePolymorphicCaseBuilder<TConcreteSource, TConcreteDestination> Map<TConcreteSource, TConcreteDestination>()
        where TConcreteSource : TSourceProperty
        where TConcreteDestination : TDestinationProperty
    {
        var builder = new RemotePolymorphicCaseBuilder<TConcreteSource, TConcreteDestination>();
        _cases.Add(builder.Build);
        return builder;
    }

    internal IRemoteValidationMappingRule Build()
        => new RemotePolymorphicMappingRule<TSource, TDestination, TSourceProperty, TDestinationProperty>(
            _sourcePropertySegments,
            _destinationPropertySegments,
            _destinationPropertyAccessor,
            _cases.Select(f => f()).ToArray());
}
