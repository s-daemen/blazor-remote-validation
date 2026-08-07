using System.Linq.Expressions;

namespace BlazorRemoteValidation;

public static class RemoteValidationMapBuilder
{
    public static RemoteValidationMapBuilder<TSource, TDestination> For<TSource, TDestination>()
        => new();
}

public sealed class RemoteValidationMapBuilder<TSource, TDestination>
{
    private readonly List<IRemoteValidationMappingRule> _mappings;

    internal RemoteValidationMapBuilder() => _mappings = [];

    internal RemoteValidationMapBuilder(List<IRemoteValidationMappingRule> mappings) => _mappings = mappings;

    public RemoteValidationMapBuilder<TSource, TDestination> Map<TValue>(
        Expression<Func<TSource, TValue>> remoteProperty,
        Expression<Func<TDestination, TValue>> field)
    {
        ArgumentNullException.ThrowIfNull(remoteProperty);
        ArgumentNullException.ThrowIfNull(field);

        return Map(
            RemoteValidationPath.FromExpression(remoteProperty, useWildcardIndices: true),
            RemoteValidationPath.FromExpression(field, useWildcardIndices: true));
    }

    public RemoteValidationMapBuilder<TSource, TDestination> Map(string remotePropertyPath, string fieldPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remotePropertyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldPath);

        return Map(RemoteValidationPath.Parse(remotePropertyPath), RemoteValidationPath.Parse(fieldPath));
    }

    public RemoteValidationMapBuilder<TSource, TDestination> MapPolymorphic<TSourceProperty, TDestinationProperty>(
        Expression<Func<TSource, TSourceProperty>> remoteProperty,
        Expression<Func<TDestination, TDestinationProperty>> field,
        Action<RemotePolymorphicMapBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty>> configure)
    {
        ArgumentNullException.ThrowIfNull(remoteProperty);
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new RemotePolymorphicMapBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty>(
            RemoteValidationPath.FromExpression(remoteProperty, useWildcardIndices: true),
            RemoteValidationPath.FromExpression(field, useWildcardIndices: true),
            remoteProperty.Compile());

        configure(builder);
        _mappings.Add(builder.Build());
        return this;
    }

    public RemoteValidationMapBuilder<TDerived, TDestination> For<TDerived>() where TDerived : TSource
        => new(_mappings);

    public IRemoteValidationMapper Build() => new RemoteValidationMapper(_mappings);

    private RemoteValidationMapBuilder<TSource, TDestination> Map(
        IReadOnlyList<RemoteValidationPathSegment> sourceSegments,
        IReadOnlyList<RemoteValidationPathSegment> destinationSegments)
    {
        _mappings.Add(new RemoteValidationMappingRule(sourceSegments, destinationSegments));
        return this;
    }
}

public sealed class RemotePolymorphicMapBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty>
{
    private readonly List<RemotePolymorphicCaseBuilderBase> _cases = [];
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

    public RemotePolymorphicCaseBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty, TConcreteSource, TConcreteDestination> Map<TConcreteSource, TConcreteDestination>()
        where TConcreteSource : TSourceProperty
        where TConcreteDestination : TDestinationProperty
    {
        var builder = new RemotePolymorphicCaseBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty, TConcreteSource, TConcreteDestination>();
        _cases.Add(builder);
        return builder;
    }

    internal IRemoteValidationMappingRule Build()
        => new RemotePolymorphicMappingRule<TSource, TDestination, TSourceProperty, TDestinationProperty>(
            _sourcePropertySegments,
            _destinationPropertySegments,
            _sourcePropertyAccessor,
            _cases.Select(x => x.Build()).ToArray());
}

public sealed class RemotePolymorphicCaseBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty, TConcreteSource, TConcreteDestination> : RemotePolymorphicCaseBuilderBase
{
    private readonly List<RemoteValidationMapping> _mappings = [];

    public RemotePolymorphicCaseBuilder<TSource, TDestination, TSourceProperty, TDestinationProperty, TConcreteSource, TConcreteDestination> Map<TValue>(
        Expression<Func<TConcreteSource, TValue>> remoteProperty,
        Expression<Func<TConcreteDestination, TValue>> field)
    {
        ArgumentNullException.ThrowIfNull(remoteProperty);
        ArgumentNullException.ThrowIfNull(field);

        _mappings.Add(new RemoteValidationMapping(
            RemoteValidationPath.FromExpression(remoteProperty, useWildcardIndices: true),
            RemoteValidationPath.FromExpression(field, useWildcardIndices: true)));

        return this;
    }

    internal override RemotePolymorphicCase Build()
        => new(typeof(TConcreteSource), _mappings.ToArray());
}

public abstract class RemotePolymorphicCaseBuilderBase
{
    internal abstract RemotePolymorphicCase Build();
}

internal interface IRemoteValidationMappingRule
{
    bool TryMap(IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath);
    bool TryMap(object? sourceInstance, IReadOnlyList<RemoteValidationPathSegment> propertyPath, out string? fieldPath);
}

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

internal sealed class RemoteValidationMapper(IEnumerable<IRemoteValidationMappingRule> mappings) : IRemoteValidationMapper
{
    private readonly IReadOnlyList<IRemoteValidationMappingRule> _mappings = mappings.ToArray();

    public string? Map(string remotePropertyPath)
        => TryMap(remotePropertyPath, out var fieldPath) ? fieldPath : null;

    public bool TryMap(string remotePropertyPath, out string? fieldPath)
        => TryMap(null, remotePropertyPath, out fieldPath);

    public string? Map(object? sourceInstance, string remotePropertyPath)
        => TryMap(sourceInstance, remotePropertyPath, out var fieldPath) ? fieldPath : null;

    public bool TryMap(object? sourceInstance, string remotePropertyPath, out string? fieldPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remotePropertyPath);

        var propertyPath = RemoteValidationPath.Parse(remotePropertyPath);

        foreach (var mapping in _mappings)
        {
            if (mapping.TryMap(sourceInstance, propertyPath, out fieldPath))
            {
                return true;
            }
        }

        fieldPath = null;
        return false;
    }
}

internal sealed record RemoteValidationMapping(
    IReadOnlyList<RemoteValidationPathSegment> SourceSegments,
    IReadOnlyList<RemoteValidationPathSegment> DestinationSegments);

internal sealed record RemotePolymorphicCase(Type ConcreteSourceType, IReadOnlyList<RemoteValidationMapping> Mappings);
