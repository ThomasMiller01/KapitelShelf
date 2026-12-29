// <copyright file="StringExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.Extensions;

/// <summary>
/// Extension methods for strings.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Shorten a text, and mark it with an ellipsis if something was cut off.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maxLength">The maximum length without the ellipsis.</param>
    /// <returns>The shortened text.</returns>
    public static string Shorten(this string text, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Length <= maxLength ? text : $"{text[..maxLength].TrimEnd()}…";
    }
}
