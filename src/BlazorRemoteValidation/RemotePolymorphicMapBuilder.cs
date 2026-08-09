using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation;

public sealed class RemotePolymorphicMapBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty>
{
    private readonly List<Func<RemotePolymorphicCase>> _cases = [];
    private readonly IReadOnlyList<RemoteValidationPathSegment> _sourcePropertySegments;
    private readonly IReadOnlyList<RemoteValidationPathSegment> _destinationPropertySegments;
    private readonly Func<TSource, TSourceProperty> _sourcePropertyAccessor;

    internal RemotePolymorphicMapBuilder(
        IReadOnlyList<RemoteValidationPathSegment> sourcePropertySegments,
        IReadOnlyList<RemoteValidationPathSegment> destinationPropertySegments,
        Func<TSource, TSourceProperty> sourcePropertyAccessor)
    {
        _sourcePropertySegments = sourcePropertySegments;
        _destinationPropertySegments = destinationPropertySegments;
        _sourcePropertyAccessor = sourcePropertyAccessor;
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
            _sourcePropertyAccessor,
            _cases.Select(f => f()).ToArray());
}
