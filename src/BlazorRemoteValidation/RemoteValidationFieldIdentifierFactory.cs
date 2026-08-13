using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Linq.Expressions;
using System.Reflection;
using BlazorRemoteValidation.Internal;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation;

public static class RemoteValidationFieldIdentifierFactory
{
    private static readonly FrozenSet<Type> IgnoredLeafTypes = new[]
    {
        typeof(bool),
        typeof(byte),
        typeof(sbyte),
        typeof(char),
        typeof(decimal),
        typeof(double),
        typeof(float),
        typeof(int),
        typeof(long),
        typeof(short),
        typeof(string),
        typeof(uint),
        typeof(ulong),
        typeof(ushort),
        typeof(DateTime),
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(Guid),
        typeof(TimeSpan),
        typeof(DateTimeOffset),
        typeof(Enum)
    }.ToFrozenSet();

    private static readonly ConcurrentDictionary<Type, ConcurrentDictionary<string, Func<object, object?>>> PropertyAccessors = new();

    public static bool TryCreate(object model, string fieldPath, out FieldIdentifier fieldIdentifier)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldPath);

        var segments = RemoteValidationPath.Parse(fieldPath);
        if (segments.Count == 0 || segments[^1].Kind != RemoteValidationPathSegmentKind.Property)
        {
            fieldIdentifier = default;
            return false;
        }

        object? current = model;

        for (var index = 0; index < segments.Count - 1; index++)
        {
            if (current is null || IsLeafType(current.GetType()))
            {
                fieldIdentifier = default;
                return false;
            }

            var segment = segments[index];
            current = segment.Kind switch
            {
                RemoteValidationPathSegmentKind.Property => GetPropertyValue(current, segment.Name!),
                RemoteValidationPathSegmentKind.Index => GetIndexedValue(current, segment.Index!.Value),
                _ => throw new InvalidOperationException("Unknown path segment kind.")
            };
        }

        if (current is null || IsLeafType(current.GetType()))
        {
            fieldIdentifier = default;
            return false;
        }

        fieldIdentifier = new FieldIdentifier(current, segments[^1].Name!);
        return true;
    }

    private static bool IsLeafType(Type type)
    {
        if (type.IsPrimitive || type.IsEnum)
        {
            return true;
        }

        return IgnoredLeafTypes.Contains(type) || type == typeof(string);
    }

    private static object? GetPropertyValue(object instance, string propertyName)
    {
        var type = instance.GetType();
        var propertyCache = PropertyAccessors.GetOrAdd(type, static _ => new ConcurrentDictionary<string, Func<object, object?>>());

        var getter = propertyCache.GetOrAdd(propertyName, static (name, state) =>
        {
            var property = state.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (property is null || !property.CanRead)
            {
                return _ => null;
            }

            var instanceParameter = Expression.Parameter(typeof(object), "instance");
            var castInstance = Expression.Convert(instanceParameter, state);
            var propertyAccess = Expression.Property(castInstance, property);
            var castResult = Expression.Convert(propertyAccess, typeof(object));
            return Expression.Lambda<Func<object, object?>>(castResult, instanceParameter).Compile();
        }, type);

        return getter(instance);
    }

    private static object? GetIndexedValue(object instance, int index)
    {
        return instance switch
        {
            IList list when index >= 0 && index < list.Count => list[index],
            Array array when index >= 0 && index < array.Length => array.GetValue(index),
            IEnumerable enumerable when index >= 0 => GetValueFromEnumerable(enumerable, index),
            _ => null
        };

        static object? GetValueFromEnumerable(IEnumerable enumerable, int targetIndex)
        {
            var currentIndex = 0;

            foreach (var item in enumerable)
            {
                if (currentIndex == targetIndex)
                {
                    return item;
                }
                currentIndex++;
            }

            return null;
        }
    }
}
