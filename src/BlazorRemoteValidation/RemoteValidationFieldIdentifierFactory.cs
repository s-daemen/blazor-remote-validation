using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorRemoteValidation;

internal static class RemoteValidationFieldIdentifierFactory
{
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
            if (current is null)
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

        if (current is null)
        {
            fieldIdentifier = default;
            return false;
        }

        fieldIdentifier = new FieldIdentifier(current, segments[^1].Name!);
        return true;
    }

    private static object? GetPropertyValue(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);

        return property?.GetValue(instance);
    }

    private static object? GetIndexedValue(object instance, int index)
    {
        return instance switch
        {
            IList list when index >= 0 && index < list.Count => list[index],
            Array array when index >= 0 && index < array.Length => array.GetValue(index),
            _ => null
        };
    }
}
