using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace BlazorRemoteValidation.Internal;

internal static class RemoteValidationPath
{
    public static IReadOnlyList<RemoteValidationPathSegment> Parse(string path)
    {
        var segments = new List<RemoteValidationPathSegment>();
        var span = path.AsSpan().Trim();
        var index = 0;

        while (index < span.Length)
        {
            switch (span[index])
            {
                case '.':
                    index++;
                    continue;
                case '[':
                    index++;
                    if (index >= span.Length)
                    {
                        throw new FormatException($"Invalid property path '{path}'.");
                    }

                    if (span[index] == '*')
                    {
                        index++;
                        ExpectClosingBracket(path, span, index);
                        segments.Add(RemoteValidationPathSegment.WildcardIndex());
                        index++;
                        continue;
                    }

                    var indexStart = index;
                    while (index < span.Length && char.IsDigit(span[index]))
                    {
                        index++;
                    }

                    if (indexStart == index)
                    {
                        throw new FormatException($"Invalid property path '{path}'.");
                    }

                    ExpectClosingBracket(path, span, index);
                    var value = int.Parse(span[indexStart..index], CultureInfo.InvariantCulture);
                    segments.Add(RemoteValidationPathSegment.ForIndex(value));
                    index++;
                    continue;
                default:
                    var nameStart = index;
                    while (index < span.Length && span[index] is not '.' and not '[')
                    {
                        index++;
                    }

                    var propertyName = span[nameStart..index].Trim().ToString();
                    if (propertyName.Length == 0)
                    {
                        throw new FormatException($"Invalid property path '{path}'.");
                    }

                    segments.Add(RemoteValidationPathSegment.Property(propertyName));
                    continue;
            }
        }

        return segments;
    }

    public static IReadOnlyList<RemoteValidationPathSegment> FromExpression<TModel, TValue>(
        Expression<Func<TModel, TValue>> expression,
        bool useWildcardIndices)
    {
        var segments = new List<RemoteValidationPathSegment>();
        ExtractSegments(expression.Body, segments, useWildcardIndices);
        return segments;
    }

    public static bool TryMatch(
        IReadOnlyList<RemoteValidationPathSegment> template,
        IReadOnlyList<RemoteValidationPathSegment> candidate,
        out IReadOnlyList<int> capturedIndices)
    {
        var captures = new List<int>();
        capturedIndices = captures;

        if (template.Count != candidate.Count)
        {
            return false;
        }

        for (var i = 0; i < template.Count; i++)
        {
            var templateSegment = template[i];
            var candidateSegment = candidate[i];

            if (templateSegment.Kind != candidateSegment.Kind)
            {
                return false;
            }

            if (templateSegment.Kind == RemoteValidationPathSegmentKind.Property)
            {
                if (!string.Equals(templateSegment.Name, candidateSegment.Name, StringComparison.Ordinal))
                {
                    return false;
                }

                continue;
            }

            if (templateSegment.IsWildcardIndex)
            {
                captures.Add(candidateSegment.Index!.Value);
                continue;
            }

            if (templateSegment.Index != candidateSegment.Index)
            {
                return false;
            }
        }

        return true;
    }

    public static bool TryMatchPrefix(
        IReadOnlyList<RemoteValidationPathSegment> prefixTemplate,
        IReadOnlyList<RemoteValidationPathSegment> candidate,
        out IReadOnlyList<int> capturedIndices,
        out IReadOnlyList<RemoteValidationPathSegment> remainder)
    {
        var captures = new List<int>();
        capturedIndices = captures;

        if (prefixTemplate.Count > candidate.Count)
        {
            remainder = candidate;
            return false;
        }

        for (var i = 0; i < prefixTemplate.Count; i++)
        {
            var templateSegment = prefixTemplate[i];
            var candidateSegment = candidate[i];

            if (templateSegment.Kind != candidateSegment.Kind)
            {
                remainder = candidate;
                return false;
            }

            if (templateSegment.Kind == RemoteValidationPathSegmentKind.Property)
            {
                if (!string.Equals(templateSegment.Name, candidateSegment.Name, StringComparison.Ordinal))
                {
                    remainder = candidate;
                    return false;
                }

                continue;
            }

            if (templateSegment.IsWildcardIndex)
            {
                captures.Add(candidateSegment.Index!.Value);
                continue;
            }

            if (templateSegment.Index != candidateSegment.Index)
            {
                remainder = candidate;
                return false;
            }
        }

        remainder = candidate.Skip(prefixTemplate.Count).ToArray();
        return true;
    }

    public static string Format(
        IReadOnlyList<RemoteValidationPathSegment> pathSegments,
        IReadOnlyList<int> capturedIndices)
    {
        var builder = new StringBuilder();
        var captureIndex = 0;

        foreach (var segment in pathSegments)
        {
            if (segment.Kind == RemoteValidationPathSegmentKind.Property)
            {
                if (builder.Length > 0)
                {
                    builder.Append('.');
                }

                builder.Append(segment.Name);
                continue;
            }

            builder.Append('[');
            if (segment.IsWildcardIndex)
            {
                if (captureIndex >= capturedIndices.Count)
                {
                    throw new InvalidOperationException("Insufficient index captures for destination path.");
                }

                builder.Append(capturedIndices[captureIndex++].ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                builder.Append(segment.Index!.Value.ToString(CultureInfo.InvariantCulture));
            }

            builder.Append(']');
        }

        return builder.ToString();
    }

    private static void ExtractSegments(
        Expression expression,
        ICollection<RemoteValidationPathSegment> segments,
        bool useWildcardIndices)
    {
        expression = UnwrapConversion(expression);

        switch (expression)
        {
            case MemberExpression memberExpression:
                if (memberExpression.Expression is not null)
                {
                    ExtractSegments(memberExpression.Expression, segments, useWildcardIndices);
                }

                if (memberExpression.Member is PropertyInfo)
                {
                    segments.Add(RemoteValidationPathSegment.Property(memberExpression.Member.Name));
                }
                break;
            case MethodCallExpression methodCallExpression when methodCallExpression.Method.Name == "get_Item":
                if (methodCallExpression.Object is null || methodCallExpression.Arguments.Count != 1)
                {
                    throw new NotSupportedException($"Unsupported indexer expression '{expression}'.");
                }

                ExtractSegments(methodCallExpression.Object, segments, useWildcardIndices);
                segments.Add(CreateIndexSegment(methodCallExpression.Arguments[0], useWildcardIndices));
                break;
            case BinaryExpression binaryExpression when binaryExpression.NodeType == ExpressionType.ArrayIndex:
                ExtractSegments(binaryExpression.Left, segments, useWildcardIndices);
                segments.Add(CreateIndexSegment(binaryExpression.Right, useWildcardIndices));
                break;
            case IndexExpression indexExpression when indexExpression.Arguments.Count == 1:
                ExtractSegments(indexExpression.Object!, segments, useWildcardIndices);
                segments.Add(CreateIndexSegment(indexExpression.Arguments[0], useWildcardIndices));
                break;
            case ParameterExpression:
                break;
            default:
                throw new NotSupportedException($"Unsupported property expression '{expression}'.");
        }
    }

    private static RemoteValidationPathSegment CreateIndexSegment(Expression expression, bool useWildcardIndices)
    {
        if (useWildcardIndices)
        {
            return RemoteValidationPathSegment.WildcardIndex();
        }

        expression = UnwrapConversion(expression);

        if (expression is ConstantExpression { Value: int indexValue })
        {
            return RemoteValidationPathSegment.ForIndex(indexValue);
        }

        var compiledValue = Expression.Lambda<Func<int>>(expression).Compile().Invoke();
        return RemoteValidationPathSegment.ForIndex(compiledValue);
    }

    private static Expression UnwrapConversion(Expression expression)
    {
        while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
        {
            expression = unaryExpression.Operand;
        }

        return expression;
    }

    private static void ExpectClosingBracket(string originalPath, ReadOnlySpan<char> span, int index)
    {
        if (index >= span.Length || span[index] != ']')
        {
            throw new FormatException($"Invalid property path '{originalPath}'.");
        }
    }
}

internal enum RemoteValidationPathSegmentKind
{
    Property,
    Index
}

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
