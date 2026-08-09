namespace BlazorRemoteValidation.Internal;

internal readonly record struct RemoteValidationPathSegment(
    RemoteValidationPathSegmentKind Kind,
    string? Name,
    int? Index,
    bool IsWildcardIndex)
{
    public static RemoteValidationPathSegment Property(string name)
        => new(RemoteValidationPathSegmentKind.Property, name, null, false);

    public static RemoteValidationPathSegment ForIndex(int index)
        => new(RemoteValidationPathSegmentKind.Index, null, index, false);

    public static RemoteValidationPathSegment WildcardIndex()
        => new(RemoteValidationPathSegmentKind.Index, null, null, true);
}
