namespace BlazorRemoteValidation;

public interface IRemoteValidationMapper
{
    string? Map(string remotePropertyPath);
    bool TryMap(string remotePropertyPath, out string? fieldPath);
    string? Map(object? sourceInstance, string remotePropertyPath);
    bool TryMap(object? sourceInstance, string remotePropertyPath, out string? fieldPath);
}
