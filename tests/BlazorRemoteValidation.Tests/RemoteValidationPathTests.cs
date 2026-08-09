using System.Linq.Expressions;
using BlazorRemoteValidation.Internal;

namespace BlazorRemoteValidation.Tests;

public sealed class RemoteValidationPathTests
{
    [Theory]
    [InlineData("Customer.Name", new[] { "Customer", "Name" })]
    [InlineData("LineItems[3].Sku", new[] { "LineItems", "[3]", "Sku" })]
    [InlineData("LineItems[*].Quantity", new[] { "LineItems", "[*]", "Quantity" })]
    public void Parse_WhenPathContainsPropertiesIndicesAndWildcards_ReturnsExpectedSegments(string path, string[] expectedSegments)
    {
        var segments = RemoteValidationPath.Parse(path);

        Assert.Equal(expectedSegments.Length, segments.Count);

        for (var index = 0; index < expectedSegments.Length; index++)
        {
            AssertSegment(expectedSegments[index], segments[index]);
        }
    }

    [Theory]
    [InlineData("LineItems[")]
    [InlineData("Customer[")]
    [InlineData("LineItems[]")]
    [InlineData("LineItems[abc].Sku")]
    [InlineData("LineItems[*")]
    public void Parse_WhenPathIsMalformed_ThrowsFormatException(string path)
    {
        Assert.Throws<FormatException>(() => RemoteValidationPath.Parse(path));
    }

    [Fact]
    public void TryMatchAndFormat_WhenCapturingIndices_PreservesOrderAndFormatsPath()
    {
        var template = RemoteValidationPath.Parse("Orders[*].Lines[*].Quantity");
        var candidate = RemoteValidationPath.Parse("Orders[2].Lines[5].Quantity");

        Assert.True(RemoteValidationPath.TryMatch(template, candidate, out var capturedIndices));
        Assert.Equal([2, 5], capturedIndices);
        Assert.Equal("Orders[2].Lines[5].Quantity", RemoteValidationPath.Format(template, capturedIndices));
    }

    [Fact]
    public void TryMatchPrefix_WhenTemplateMatchesNestedPath_ReturnsCapturedIndicesAndRemainder()
    {
        var prefixTemplate = RemoteValidationPath.Parse("LineItems[*]");
        var candidate = RemoteValidationPath.Parse("LineItems[7].Sku");

        Assert.True(RemoteValidationPath.TryMatchPrefix(prefixTemplate, candidate, out var capturedIndices, out var remainder));
        Assert.Equal([7], capturedIndices);
        Assert.Single(remainder);
        AssertSegment("Sku", remainder[0]);
    }

    [Fact]
    public void FromExpression_WhenUsingListAndArrayIndexers_ReturnsExpectedSegments()
    {
        var listSegments = RemoteValidationPath.FromExpression<ExpressionModel, string>(model => model.Orders[1].Sku, useWildcardIndices: false);
        var arraySegments = RemoteValidationPath.FromExpression<ExpressionModel, string>(model => model.ArrayItems[2].Sku, useWildcardIndices: false);

        AssertPath(listSegments, "Orders", "[1]", "Sku");
        AssertPath(arraySegments, "ArrayItems", "[2]", "Sku");
    }

    [Fact]
    public void FromExpression_WhenExpressionShapeIsUnsupported_ThrowsNotSupportedException()
    {
        Assert.Throws<NotSupportedException>(() => RemoteValidationPath.FromExpression<ExpressionModel, string>(model => model.ToString()!, useWildcardIndices: false));
    }

    private static void AssertPath(IReadOnlyList<RemoteValidationPathSegment> segments, params string[] expectedSegments)
    {
        Assert.Equal(expectedSegments.Length, segments.Count);

        for (var index = 0; index < expectedSegments.Length; index++)
        {
            AssertSegment(expectedSegments[index], segments[index]);
        }
    }

    private static void AssertSegment(string expected, RemoteValidationPathSegment segment)
    {
        switch (expected)
        {
            case "[*]":
                Assert.Equal(RemoteValidationPathSegmentKind.Index, segment.Kind);
                Assert.True(segment.IsWildcardIndex);
                Assert.Null(segment.Name);
                Assert.Null(segment.Index);
                break;
            default:
                if (expected.StartsWith("[", StringComparison.Ordinal) && expected.EndsWith(']'))
                {
                    Assert.Equal(RemoteValidationPathSegmentKind.Index, segment.Kind);
                    Assert.False(segment.IsWildcardIndex);
                    Assert.Null(segment.Name);
                    Assert.Equal(int.Parse(expected[1..^1]), segment.Index);
                    break;
                }

                Assert.Equal(RemoteValidationPathSegmentKind.Property, segment.Kind);
                Assert.False(segment.IsWildcardIndex);
                Assert.Equal(expected, segment.Name);
                Assert.Null(segment.Index);
                break;
        }
    }

    private sealed class ExpressionModel
    {
        public List<ExpressionLine> Orders { get; set; } = [];
        public ExpressionLine[] ArrayItems { get; set; } = [];
    }

    private sealed class ExpressionLine
    {
        public string Sku { get; set; } = string.Empty;
    }
}