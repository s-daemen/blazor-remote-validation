using System.Linq.Expressions;

namespace BlazorRemoteValidation;

public interface IRemoteValidationMapper
{
    string? Map(string remotePropertyPath);
    bool TryMap(string remotePropertyPath, out string? fieldPath);

    string? Map(object? destinationInstance, string remotePropertyPath);
    bool TryMap(object? destinationInstance, string remotePropertyPath, out string? fieldPath);
}

/// <summary>
/// Defines a mapper that allows to be registered with Dependency Injection
/// </summary>
/// <typeparam name="TSource"></typeparam>
/// <typeparam name="TDestination"></typeparam>
public interface IRemoteValidationMapper<TSource, TDestination> : IRemoteValidationMapper
{
}