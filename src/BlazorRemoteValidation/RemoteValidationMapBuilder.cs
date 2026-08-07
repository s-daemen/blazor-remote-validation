using System.Linq.Expressions;

namespace BlazorRemoteValidation;

public static class RemoteValidationMapBuilder
{
    public static RemoteValidationMapBuilder<TSource, TDestination> For<TSource, TDestination>()
        => new();
}

public sealed class RemoteValidationMapBuilder<TSource, TDestination>
{
    private readonly List<RemoteValidationMapping> _mappings;

    internal RemoteValidationMapBuilder() => _mappings = [];

    internal RemoteValidationMapBuilder(List<RemoteValidationMapping> mappings) => _mappings = mappings;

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

    public RemoteValidationMapBuilder<TDerived, TDestination> ForDerived<TDerived>() where TDerived : TSource
        => new(_mappings);

    public IRemoteValidationMapper Build() => new RemoteValidationMapper(_mappings);

    private RemoteValidationMapBuilder<TSource, TDestination> Map(
        IReadOnlyList<RemoteValidationPathSegment> sourceSegments,
        IReadOnlyList<RemoteValidationPathSegment> destinationSegments)
    {
        _mappings.Add(new RemoteValidationMapping(sourceSegments, destinationSegments));
        return this;
    }
}

internal sealed class RemoteValidationMapper(IEnumerable<RemoteValidationMapping> mappings) : IRemoteValidationMapper
{
    private readonly IReadOnlyList<RemoteValidationMapping> _mappings = mappings.ToArray();

    public string? Map(string remotePropertyPath)
        => TryMap(remotePropertyPath, out var fieldPath) ? fieldPath : null;

    public bool TryMap(string remotePropertyPath, out string? fieldPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remotePropertyPath);

        var propertyPath = RemoteValidationPath.Parse(remotePropertyPath);

        foreach (var mapping in _mappings)
        {
            if (!RemoteValidationPath.TryMatch(mapping.SourceSegments, propertyPath, out var capturedIndices))
            {
                continue;
            }

            fieldPath = RemoteValidationPath.Format(mapping.DestinationSegments, capturedIndices);
            return true;
        }

        fieldPath = null;
        return false;
    }
}

internal sealed record RemoteValidationMapping(
    IReadOnlyList<RemoteValidationPathSegment> SourceSegments,
    IReadOnlyList<RemoteValidationPathSegment> DestinationSegments);
