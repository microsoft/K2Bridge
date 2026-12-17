// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.
// See LICENSE file in the project root for full license information.

namespace K2Bridge.Tests.UnitTests.Visitors;

using K2Bridge.Models.Request.Queries;
using K2Bridge.Visitors;
using Lucene.Net.QueryParsers;
using NUnit.Framework;

[TestFixture]
public class QueryStringClauseVisitorTests
{
    [TestCase(ExpectedResult = "* has \"myPhrase\"")]
    public string Visit_WithSimplePhrase_ReturnsHasResponse()
    {
        var queryClause = CreateQueryStringClause("myPhrase", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* has \"myPhrase\") and (* has \"herPhrase\")")]
    public string Visit_WithMultiplePhrase_ReturnsHasAndResponse()
    {
        var queryClause = CreateQueryStringClause("myPhrase AND herPhrase", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* has \"myPhrase\") or (* has \"herPhrase\")")]
    public string Visit_WithMultipleOrPhrase_ReturnsHasOrResponse()
    {
        var queryClause = CreateQueryStringClause("myPhrase OR herPhrase", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* !has \"myPhrase\") and (* !has \"herPhrase\")")]
    public string Visit_WithMultipleNotPhrase_ReturnsHasAndNotResponse()
    {
        var queryClause = CreateQueryStringClause("NOT myPhrase AND NOT herPhrase", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* has \"Dogs\") and (* contains \"My cats\")")]
    public string Visit_WithQuotationPhrase_ReturnsContainsResponse()
    {
        var queryClause = CreateQueryStringClause("Dogs AND \"My cats\"", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* has \"shouldBeFirst\") and (* has \"shouldBeSecond\") and (['this'].['that'] has \"shouldBeThird\") and (['that'].['this'] contains \"should be fourth\")")]
    public string Visit_WithDynamicFields_ReturnsSortedResponse()
    {
        var queryClause = CreateQueryStringClause("this.that:shouldBeThird AND shouldBeFirst AND that.this:\"should be fourth\" AND shouldBeSecond", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = "(* has \"Tokyo\") and (* contains \"Haneda International\") or ((* has \"A\") and (* contains \"b c\"))")]
    public string Visit_WithMultipleQuotationPhrase_ReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause("Tokyo AND \"Haneda International\" OR (A AND \"b c\")", true);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = @"* has ""\""Get""")]
    public string Visit_WithEscapedQuotationPhrase_ReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause(@"\""Get", false);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = @"* has ""{\""Get}""")]
    public string Visit_WithBrackets_ReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause(@"\{\""Get\}", false);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = @"* has ""Get""")]
    public string Visit_WithQuoted_OpensQuoteReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause(@"""Get""", false);

        return VisitQuery(queryClause);
    }

    [TestCase]
    public void Visit_WithIncorrectlyQuoted_Throws()
    {
        Assert.Throws<ParseException>(() =>
        {
            var queryClause = CreateQueryStringClause(@"""Get", false);

            VisitQuery(queryClause);
        });
    }

    [TestCase(ExpectedResult = "* has \"\\\\dev\\\\kusto\\\\K2Bridge\"")]
    public string Visit_WithBreakQuotePhrase_ReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause(@"\\dev\\kusto\\K2Bridge", false);

        return VisitQuery(queryClause);
    }

    [TestCase(ExpectedResult = null)]
    public string Visit_WithEmptyQuotePhrase_ReturnsAndContainsResponse()
    {
        var queryClause = CreateQueryStringClause("\"\"", false);

        return VisitQuery(queryClause);
    }

    [TestCase(">=5", ExpectedResult = "['count'] >=5")]
    [TestCase("< -1.5", ExpectedResult = "['count'] < -1.5")]
    [TestCase("> .5", ExpectedResult = "['count'] > 0.5")]
    [TestCase(">=-.5e1", ExpectedResult = "['count'] >=-0.5e1")]
    [TestCase(">   .5", ExpectedResult = "['count'] >   0.5")]
    public string Visit_WithNumericComparisonTerm_ReturnsComparison(string phrase)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor("count", "long");
        var queryClause = new QueryStringClause { Phrase = phrase, ParsedType = QueryStringClause.Subtype.Term, ParsedFieldName = "count" };
        visitor.Visit(queryClause);
        return queryClause.KustoQL;
    }

    [TestCase("5", ExpectedResult = "['count'] == 5")]
    [TestCase("-1.5e3", ExpectedResult = "['count'] == -1.5e3")]
    [TestCase(".5", ExpectedResult = "['count'] == 0.5")]
    [TestCase("-.5", ExpectedResult = "['count'] == -0.5")]
    public string Visit_WithNumericEqualityTerm_ReturnsEquality(string phrase)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor("count", "long");
        var queryClause = new QueryStringClause { Phrase = phrase, ParsedType = QueryStringClause.Subtype.Term, ParsedFieldName = "count" };
        visitor.Visit(queryClause);
        return queryClause.KustoQL;
    }

    [TestCase("> 1 or true")]
    [TestCase("1,000")]
    [TestCase("\u0661\u0662")]
    [TestCase(">\u0661\u0662")]
    [TestCase(">1111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111x")]
    public void Visit_WithInvalidNumericTerm_ThrowsException(string phrase)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor("count", "long");
        var queryClause = new QueryStringClause { Phrase = phrase, ParsedType = QueryStringClause.Subtype.Term, ParsedFieldName = "count" };

        Assert.Throws<IllegalClauseException>(() => visitor.Visit(queryClause));
    }

    [TestCase(null, ExpectedResult = "* has \"a\\r\\nb\"")]
    [TestCase("Term", ExpectedResult = "['text'] has \"a\\r\\nb\"")]
    [TestCase("Phrase", ExpectedResult = "['text'] contains \"a\\r\\nb\"")]
    [TestCase("Wildcard", ExpectedResult = "['text'] matches regex \"a\\r\\nb\"")]
    [TestCase("Prefix", ExpectedResult = "['text'] hasprefix \"a\\r\\nb\"")]
    public string Visit_WithLineBreakInText_EscapesLineBreaks(string parsedType)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor("text", "string");
        var queryClause = new QueryStringClause { Phrase = "a\r\nb", ParsedType = parsedType == null ? null : System.Enum.Parse<QueryStringClause.Subtype>(parsedType), ParsedFieldName = "text" };
        visitor.Visit(queryClause);
        return queryClause.KustoQL;
    }

    [TestCase("a\\*b?c*", ExpectedResult = "['text'] matches regex \"a\\\\*b(.)c(.)*\"")]
    [TestCase("a\"b*", ExpectedResult = "['text'] matches regex \"a\\\"b(.)*\"")]
    public string Visit_WithWildcardEscapes_KeepsRegexEscaping(string phrase)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor("text", "string");
        var queryClause = new QueryStringClause { Phrase = phrase, ParsedType = QueryStringClause.Subtype.Wildcard, ParsedFieldName = "text" };
        visitor.Visit(queryClause);
        return queryClause.KustoQL;
    }

    private static string VisitQuery(QueryStringClause queryStringClause)
    {
        var visitor = VisitorTestsUtils.CreateAndVisitRootVisitor();
        visitor.Visit(queryStringClause);
        return queryStringClause.KustoQL;
    }

    private static QueryStringClause CreateQueryStringClause(string phrase, bool wildcard)
    {
        return new QueryStringClause
        {
            Phrase = phrase,
            Wildcard = wildcard,
            Default = "*",
        };
    }
}
