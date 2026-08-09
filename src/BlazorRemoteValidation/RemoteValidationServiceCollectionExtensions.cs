using System.Reflection;
using BlazorRemoteValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

public static class RemoteValidationServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRemoteValidationMapper<TProfile, TSource, TDestination>()
            where TProfile : class, IRemoteValidationMappingProfile<TSource, TDestination>
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<IRemoteValidationMappingProfile<TSource, TDestination>, TProfile>();
            EnsureTypedMapperRegistration<TSource, TDestination>(services);
            return services;
        }

        public IServiceCollection AddRemoteValidationMappersFromAssemblyContaining<TMarker>()
            => AddRemoteValidationMappersFromAssembly(services, typeof(TMarker).Assembly);

        public IServiceCollection AddRemoteValidationMappersFromAssembly(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(assembly);

            var profileInterfaceType = typeof(IRemoteValidationMappingProfile<,>);

            var profiles = assembly
                .DefinedTypes
                .Where(type => type is { IsClass: true, IsAbstract: false })
                .SelectMany(
                    type => type
                        .ImplementedInterfaces
                        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == profileInterfaceType)
                        .Select(i => new
                        {
                            ImplementationType = type.AsType(),
                            ProfileInterface = i,
                            SourceType = i.GenericTypeArguments[0],
                            DestinationType = i.GenericTypeArguments[1]
                        }))
                .ToArray();

            foreach (var profile in profiles)
            {
                services.AddSingleton(profile.ProfileInterface, profile.ImplementationType);
                EnsureTypedMapperRegistration(services, profile.SourceType, profile.DestinationType);
            }

            return services;
        }
    }

    private static void EnsureTypedMapperRegistration<TSource, TDestination>(IServiceCollection services)
    {
        var mapperType = typeof(IRemoteValidationMapper<TSource, TDestination>);
        if (services.Any(descriptor => descriptor.ServiceType == mapperType))
        {
            return;
        }

        services.AddSingleton<IRemoteValidationMapper<TSource, TDestination>>(provider =>
        {
            var builder = RemoteValidationMapBuilder.For<TSource, TDestination>();
            var profiles = provider.GetServices<IRemoteValidationMappingProfile<TSource, TDestination>>();

            foreach (var profile in profiles)
            {
                profile.Configure(builder);
            }

            return builder.Build();
        });
    }

    private static void EnsureTypedMapperRegistration(IServiceCollection services, Type sourceType, Type destinationType)
    {
        var method = typeof(RemoteValidationServiceCollectionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(EnsureTypedMapperRegistration)
                && m.IsGenericMethodDefinition
                && m.GetParameters().Length == 1
                && m.GetParameters()[0].ParameterType == typeof(IServiceCollection));

        var genericMethod = method?.MakeGenericMethod(sourceType, destinationType)
            ?? throw new InvalidOperationException("Unable to resolve typed mapper registration method.");

        genericMethod.Invoke(null, [services]);
    }
}
