using System.Linq.Expressions;

namespace BlazorRemoteValidation;

public interface IRemoteValidationMapper
{
    string? Map(string remotePropertyPath);
    bool TryMap(string remotePropertyPath, out string? fieldPath);

    string? Map(object? sourceInstance, string remotePropertyPath);
    bool TryMap(object? sourceInstance, string remotePropertyPath, out string? fieldPath);
}

/// <summary>
/// Defines a mapper that allows to be registered with Dependency Injection
/// </summary>
/// <typeparam name="TSource"></typeparam>
/// <typeparam name="TDestination"></typeparam>
public interface IRemoteValidationMapper<TSource, TDestination> : IRemoteValidationMapper
{
}