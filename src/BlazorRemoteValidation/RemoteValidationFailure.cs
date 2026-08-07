namespace BlazorRemoteValidation;

public sealed record RemoteValidationFailure(string? PropertyPath, string ErrorMessage);
