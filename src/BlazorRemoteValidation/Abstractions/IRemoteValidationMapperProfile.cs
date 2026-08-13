namespace BlazorRemoteValidation;

public interface IRemoteValidationMappingProfile<TSource, TDestination>
{
    void Configure(RemoteValidationMapBuilder<TSource, TDestination> builder);
}