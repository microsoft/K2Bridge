// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.
// See LICENSE file in the project root for full license information.

namespace K2Bridge.Tests.UnitTests.Visitors;

using K2Bridge.Models.Request.Queries;
using K2Bridge.Visitors;
using NUnit.Framework;

[TestFixture]
public class RangeVisitorTests
{
    [TestCase(
        ExpectedResult = "['myField'] >= 3 and ['myField'] < 5",
        TestName = "Visit_WithBasicInput_ReturnsValidResponse")]
    public string TestBasicRangeVisitor()
    {
        var rangeClause = CreateRangeClause("myField", "3", null, null, "5", "other");

        return VisitRangeClause(rangeClause, "myField", "integer");
    }

    [TestCase(
        ExpectedResult =
        "['myField'] >= unixtime_milliseconds_todatetime(1212121121) and ['myField'] <= unixtime_milliseconds_todatetime(2121212121)",
        TestName = "Visit_WithEpochInput_ReturnsValidResponse")]
    public string TestEpochBasicRangeVisitor()
    {
        var rangeClause = CreateRangeClause("myField", "1212121121", null, "2121212121", null, "epoch_millis");

        return VisitRangeClause(rangeClause);
    }

    [Test]
    public void Visit_WithMissingFieldNameInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause(null, "3", null, null, "5", "other");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause));
    }

    [Test]
    public void Visit_WithMissingGTEInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", null, null, null, "5", "other");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause, type: "integer"));
    }

    [Test]
    public void Visit_WithMissingLTEInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", "5", null, null, null, "other");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause, type: "integer"));
    }

    [Test]
    public void Visit_WithEpochMissingGTEInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", null, null, null, "5", "epoch_millis");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause));
    }

    [Test]
    public void Visit_WithEpochMissingLTEInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", "5", null, null, null, "epoch_millis");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause));
    }

    [Test]
    public void Visit_WithNonNumericEpochInput_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", "0) or (1", null, "5", null, "epoch_millis");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause));
    }

    [Test]
    public void Visit_WithNonNumericValueOnNumericField_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", "3 or true", null, null, "5", "other");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause, type: "integer"));
    }

    [Test]
    public void Visit_WithLongMalformedNumericValue_ThrowsQuickly()
    {
        var malformed = new string('1', 50000) + "." + new string('1', 50000) + "x";
        var rangeClause = CreateRangeClause("myField", malformed, null, null, "5", "other");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause, type: "integer"));
        Assert.Less(stopwatch.ElapsedMilliseconds, 1000);
    }

    [TestCase(
        ExpectedResult = "0 >= strcmp('a\\'b', tostring(['myField'])) and 0 < strcmp('c', tostring(['myField']))",
        TestName = "Visit_WithQuoteInTextInput_EscapesValue")]
    public string TestTextRangeVisitorEscapesValue()
    {
        var rangeClause = CreateRangeClause("myField", "a'b", null, null, "c", "other");

        return VisitRangeClause(rangeClause);
    }

    [TestCase(
        ExpectedResult = "0 >= strcmp('a\\r\\nb', tostring(['myField'])) and 0 < strcmp('c', tostring(['myField']))",
        TestName = "Visit_WithLineBreakInTextInput_EscapesValue")]
    public string TestTextRangeVisitorEscapesLineBreaks()
    {
        var rangeClause = CreateRangeClause("myField", "a\r\nb", null, null, "c", "other");

        return VisitRangeClause(rangeClause);
    }

    [Test]
    public void Visit_WithNonAsciiDigitsOnNumericField_ThrowsException()
    {
        var rangeClause = CreateRangeClause("myField", "\u0661\u0662", null, null, "5", "other");

        Assert.Throws(typeof(IllegalClauseException), () => VisitRangeClause(rangeClause, type: "integer"));
    }

    [TestCase(
        ExpectedResult = "['myField'] >= 0.5 and ['myField'] < -0.5",
        TestName = "Visit_WithLeadingDotNumericInput_NormalizesValue")]
    public string TestLeadingDotNumericRangeVisitor()
    {
        var rangeClause = CreateRangeClause("myField", ".5", null, null, "-.5", "other");

        return VisitRangeClause(rangeClause, type: "integer");
    }

    [Test]
    public void Visit_WithUnknownFieldType_ThrowsWithoutFieldName()
    {
        var rangeClause = CreateRangeClause("secretField", "a", null, null, "b", "other");

        var exception = Assert.Throws<IllegalClauseException>(() => VisitRangeClause(rangeClause));
        StringAssert.DoesNotContain("secretField", exception.Message);
    }

    private static string VisitRangeClause(RangeClause clause, string fieldName = "myField", string type = "string")
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor(fieldName, type);
        visitor.Visit(clause);
        return clause.KustoQL;
    }

    private static RangeClause CreateRangeClause(
#pragma warning disable CS8632 // The annotation for nullable reference types should only be used in code within a '#nullable' annotations context.
#pragma warning disable SA1114 // Parameter list should follow declaration
            string fieldName, string gte, string gt, string lte, string lt, string format)
#pragma warning restore SA1114 // Parameter list should follow declaration
#pragma warning restore CS8632 // The annotation for nullable reference types should only be used in code within a '#nullable' annotations context.
    {
        return new RangeClause
        {
            FieldName = fieldName,
            GTEValue = gte,
            GTValue = gt,
            LTValue = lt,
            LTEValue = lte,
            Format = format,
        };
    }
}
