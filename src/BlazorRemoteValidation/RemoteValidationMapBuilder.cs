using System.Linq.Expressions;
using BlazorRemoteValidation.Internal;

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

    public RemoteValidationMapBuilder<TSource, TDestination> Map<TSourceValue, TDestinationValue>(
        Expression<Func<TSource, TSourceValue>> remoteProperty,
        Expression<Func<TDestination, TDestinationValue>> field)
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

    public IRemoteValidationMapper<TSource, TDestination> Build() => new RemoteValidationMapper<TSource, TDestination>(_mappings);

    private RemoteValidationMapBuilder<TSource, TDestination> Map(
        IReadOnlyList<RemoteValidationPathSegment> sourceSegments,
        IReadOnlyList<RemoteValidationPathSegment> destinationSegments)
    {
        _mappings.Add(new RemoteValidationMappingRule(sourceSegments, destinationSegments));
        return this;
    }
}
