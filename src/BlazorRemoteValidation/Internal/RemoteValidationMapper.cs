using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation;

internal sealed class RemoteValidationMapper<TSource, TDestination>(IEnumerable<IRemoteValidationMappingRule> mappings) : IRemoteValidationMapper<TSource, TDestination>
{
    private readonly IReadOnlyList<IRemoteValidationMappingRule> _mappings = mappings.ToArray();

    public string? Map(string remotePropertyPath)
        => TryMap(remotePropertyPath, out var fieldPath) ? fieldPath : null;

    public bool TryMap(string remotePropertyPath, out string? fieldPath)
        => TryMap(default(TSource), remotePropertyPath, out fieldPath);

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
