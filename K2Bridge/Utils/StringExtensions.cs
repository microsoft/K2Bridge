// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.
// See LICENSE file in the project root for full license information.

namespace K2Bridge.Utils;

using System;

/// <summary>
/// String extensions methods.
/// </summary>
public static class StringExtensions
{
    public static string EscapeSlashes(this string str)
    {
        Ensure.IsNotNullOrEmpty(str, nameof(str), "Input cannot be null");

        return str.Replace(@"\", @"\\", StringComparison.OrdinalIgnoreCase);
    }

    public static string QuoteKustoTable(this string table) => table.QuoteKustoIdentifier();

    /// <summary>
    /// Quotes a table, column or other entity name as a bracketed Kusto identifier, e.g. <c>['my column']</c>.
    /// </summary>
    /// <param name="name">The identifier to quote.</param>
    /// <returns>The escaped, bracketed identifier.</returns>
    public static string QuoteKustoIdentifier(this string name) => $"['{name.EscapeKustoSingleQuotedString()}']";

    /// <summary>
    /// Escapes a value so it can be safely embedded in a single-quoted Kusto string literal or bracketed identifier.
    /// </summary>
    /// <param name="str">The value to escape.</param>
    /// <returns>The escaped value.</returns>
    public static string EscapeKustoSingleQuotedString(this string str) =>
        str?.Replace(@"\", @"\\", StringComparison.Ordinal).Replace("'", @"\'", StringComparison.Ordinal).EscapeKustoLineBreaks();

    /// <summary>
    /// Escapes a value so it can be safely embedded in a double-quoted Kusto string literal.
    /// </summary>
    /// <param name="str">The value to escape.</param>
    /// <returns>The escaped value.</returns>
    public static string EscapeKustoDoubleQuotedString(this string str) =>
        str?.Replace(@"\", @"\\", StringComparison.Ordinal).Replace("\"", @"\""", StringComparison.Ordinal).EscapeKustoLineBreaks();

    public static string EscapeSlashesAndQuotes(this string str)
    {
        Ensure.IsNotNullOrEmpty(str, nameof(str), "Input cannot be null or empty");

        return str.EscapeSlashes().Replace(@"""", @"\""", StringComparison.OrdinalIgnoreCase);
    }

    private static string EscapeKustoLineBreaks(this string str) =>
        str.Replace("\r", @"\r", StringComparison.Ordinal).Replace("\n", @"\n", StringComparison.Ordinal);
}
