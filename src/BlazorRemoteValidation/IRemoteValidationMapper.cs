namespace BlazorRemoteValidation;

public interface IRemoteValidationMapper
{
    string? Map(string remotePropertyPath);
    bool TryMap(string remotePropertyPath, out string? fieldPath);
}
