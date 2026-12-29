// <copyright file="EPUBPageNumber.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using VersOne.Epub;
using VersOne.Epub.Schema;

namespace KapitelShelf.Api.Logic.BookParser;

/// <summary>
/// Determine the page number of .epub book files.
/// </summary>
internal static partial class EPUBPageNumber
{
    /// <summary>
    /// The average number of characters on a printed page, including spaces.
    /// EPUBs with a list of their printed pages have a median of about 1,510 characters per page.
    /// </summary>
    internal const int CharactersPerPage = 1500;

    private static readonly string[] IgnoredTextElements = ["script", "style", "title"];

    /// <summary>
    /// Get the page number from the list of printed pages or estimate it from the length of the text.
    /// </summary>
    /// <param name="book">The epub book.</param>
    /// <returns>The page number, or null if it is unknown, and whether it is an estimate.</returns>
    public static async Task<(int? pageNumber, bool isEstimated)> GetPageNumber(EpubBookRef book)
    {
        var printedPages = GetPrintedPages(book.Schema);
        if (printedPages is not null)
        {
            return (printedPages, false);
        }

        var estimatedPages = await EstimatePages(book);
        return (estimatedPages, estimatedPages is not null);
    }

    /// <summary>
    /// Remove all page lists from the epub file.
    /// </summary>
    /// <param name="epub">The epub file.</param>
    /// <returns>A copy of the epub file without page lists.</returns>
    public static async Task<Stream> RemovePageLists(Stream epub)
    {
        var result = new MemoryStream();
        await using (epub)
        {
            await epub.CopyToAsync(result);
        }

        using (var archive = new ZipArchive(result, ZipArchiveMode.Update, leaveOpen: true))
        {
            foreach (var entry in archive.Entries.ToList())
            {
                var pageListRegex = Path.GetExtension(entry.FullName).ToLowerInvariant() switch
                {
                    ".ncx" => NcxPageListRegex(),
                    ".xhtml" or ".html" or ".htm" or ".xml" => NavPageListRegex(),
                    _ => null,
                };
                if (pageListRegex is null)
                {
                    continue;
                }

                // Latin1 maps every byte to one character, so the remaining content is kept as it is
                using var content = entry.Open();
                using var reader = new StreamReader(content, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
                var text = await reader.ReadToEndAsync();
                if (!pageListRegex.IsMatch(text))
                {
                    continue;
                }

                content.SetLength(0);
                await content.WriteAsync(Encoding.Latin1.GetBytes(pageListRegex.Replace(text, string.Empty)));
            }
        }

        result.Position = 0;
        return result;
    }

    private static int? GetPrintedPages(EpubSchema schema)
    {
        // EPUB 2, some files only set the value, e.g. "page_12", and leave the label empty
        var ncxPages = (schema.Epub2Ncx?.PageList?.Items ?? [])
            .Select(x => x.NavigationLabels
                .Select(label => label.Text)
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? x.Value);

        // EPUB 3
        var navPages = (schema.Epub3NavDocument?.Navs ?? [])
            .Where(x => x.Type == Epub3StructuralSemanticsProperty.PAGE_LIST)
            .SelectMany(x => x.Ol.Lis)
            .Select(x => x.Anchor?.Text ?? x.Span?.Text);

        var pages = ncxPages
            .Concat(navPages)
            .Select(ParsePage)
            .OfType<int>()
            .ToHashSet();

        // some files only list a single page, e.g. the imprint, which says nothing about the length
        return pages.Count > 1 ? pages.Max() : null;
    }

    private static int? ParsePage(string? page)
    {
        var match = PageRegex().Match(page ?? string.Empty);
        return int.TryParse(match.Groups["number"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : null;
    }

    private static async Task<int?> EstimatePages(EpubBookRef book)
    {
        try
        {
            var characters = 0L;
            foreach (var chapter in await book.GetReadingOrderAsync())
            {
                characters += CountCharacters(await chapter.ReadContentAsync());
            }

            return characters == 0 ? null : (int)Math.Ceiling(characters / (double)CharactersPerPage);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception)
#pragma warning restore CA1031 // Do not catch general exception types
        {
            // e.g. missing or damaged chapters, the book can still be imported without a page number
            return null;
        }
    }

    private static int CountCharacters(string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var texts = (document.DocumentNode.SelectSingleNode("//body") ?? document.DocumentNode)
            .Descendants()
            .OfType<HtmlTextNode>()
            .Where(x => !IgnoredTextElements.Contains(x.ParentNode!.Name))
            .Select(x => x.Text);

        // line breaks and indentation of the html are not visible in the book
        var text = WebUtility.HtmlDecode(string.Concat(texts));
        return WhitespaceRegex().Replace(text, " ").Trim().Length;
    }

    // Matches a page number, e.g. "12" or "page_12"
    [GeneratedRegex(@"^\s*(?:page_)?(?<number>[0-9]+)\s*$")]
    private static partial Regex PageRegex();

    // Matches one or more consecutive whitespace characters
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    // Matches the '<pageList>' of a NCX file, with an optional namespace prefix
    [GeneratedRegex(@"<(?<name>(?:\w+:)?pageList)\b[^>]*?(?:/>|>.*?</\k<name>\s*>)", RegexOptions.Singleline)]
    private static partial Regex NcxPageListRegex();

    // Matches the '<nav epub:type="page-list">' of a navigation file, with an optional namespace prefix
    [GeneratedRegex(@"<(?<name>(?:\w+:)?nav)\b[^>]*\bpage-list\b[^>]*?(?:/>|>.*?</\k<name>\s*>)", RegexOptions.Singleline)]
    private static partial Regex NavPageListRegex();
}
