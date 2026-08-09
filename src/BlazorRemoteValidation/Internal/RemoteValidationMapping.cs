namespace BlazorRemoteValidation.Internal;

internal sealed record RemoteValidationMapping(
    IReadOnlyList<RemoteValidationPathSegment> SourceSegments,
    IReadOnlyList<RemoteValidationPathSegment> DestinationSegments);
