using System.Linq.Expressions;
using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation;

public sealed class RemotePolymorphicCaseBuilder<TConcreteSource, TConcreteDestination>
{
    private readonly List<RemoteValidationMapping> _mappings = [];

    public RemotePolymorphicCaseBuilder<TConcreteSource, TConcreteDestination> Map<TSourceValue, TDestinationValue>(
        Expression<Func<TConcreteSource, TSourceValue>> remoteProperty,
        Expression<Func<TConcreteDestination, TDestinationValue>> field)
    {
        ArgumentNullException.ThrowIfNull(remoteProperty);
        ArgumentNullException.ThrowIfNull(field);

        _mappings.Add(new RemoteValidationMapping(
            RemoteValidationPath.FromExpression(remoteProperty, useWildcardIndices: true),
            RemoteValidationPath.FromExpression(field, useWildcardIndices: true)));

        return this;
    }

    internal RemotePolymorphicCase Build()
        => new(typeof(TConcreteSource), typeof(TConcreteDestination), _mappings.ToArray());
}
