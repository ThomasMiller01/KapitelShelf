// <copyright file="EPUBPageNumberTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.IO.Compression;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.Logic.BookParser;
using Microsoft.AspNetCore.Http;

namespace KapitelShelf.Api.Tests.Logic.BookParser;

/// <summary>
/// Unit tests for the page number of the EPUBParser class, using real EPUB files.
/// </summary>
[TestFixture]
public class EPUBPageNumberTests
{
    private const string ShortText = "<p>Text</p>";

    /// <summary>
    /// Tests the highest page of an EPUB 2 page list is used.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Parse_UsesHighestPage_OfEpub2PageList()
    {
        var pageList = $"<pageList>{PageTarget("xii")}{PageTarget("9")}{PageTarget("217")}{PageTarget("30")}{PageTarget("400_M")}</pageList>";

        var book = await Parse(CreateEpub2(pageList, ShortText));

        AssertPageNumber(book, 217, false);
    }

    /// <summary>
    /// Tests the page value is used, if the labels of an EPUB 2 page list are empty.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Parse_UsesPageValue_WhenEpub2LabelsAreEmpty()
    {
        var pageList = $"<pageList>{PageTarget(string.Empty, "page_5")}{PageTarget(string.Empty, "page_191")}</pageList>";

        var book = await Parse(CreateEpub2(pageList, ShortText));

        AssertPageNumber(book, 191, false);
    }

    /// <summary>
    /// Tests the highest page of an EPUB 3 page list is used.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Parse_UsesHighestPage_OfEpub3PageList()
    {
        var pageList = "<nav epub:type='page-list'><ol><li><a href='c1.xhtml'>iv</a></li><li><a href='c1.xhtml'>312</a></li><li><span>311</span></li></ol></nav>";

        var book = await Parse(CreateEpub3(pageList, ShortText));

        AssertPageNumber(book, 312, false);
    }

    /// <summary>
    /// Tests page lists without usable page numbers fall back to the estimate.
    /// </summary>
    /// <param name="labels">The comma-separated labels of the page list.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TestCase("i,ii,iii")]
    [TestCase("0,-5,99999999999")]
    [TestCase("4")]
    public async Task Parse_EstimatesPages_WhenPageListIsUnusable(string labels)
    {
        ArgumentNullException.ThrowIfNull(labels);

        var pageList = $"<pageList>{string.Concat(labels.Split(',').Select(x => PageTarget(x)))}</pageList>";

        var book = await Parse(CreateEpub2(pageList, ShortText));

        AssertPageNumber(book, 1, true);
    }

    /// <summary>
    /// Tests malformed EPUB 2 page lists don't prevent the import.
    /// </summary>
    /// <param name="pageList">The malformed page list.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TestCase("<pageList><pageTarget value='7'><navLabel><text>7</text></navLabel><content src='c1.xhtml'/></pageTarget></pageList>")]
    [TestCase("<pageList><pageTarget type='normal' value='7'><content src='c1.xhtml'/></pageTarget></pageList>")]
    [TestCase("<x:pageList xmlns:x='http://www.daisy.org/z3986/2005/ncx/'><x:pageTarget type='normal'/></x:pageList>")]
    public async Task Parse_EstimatesPages_WhenEpub2PageListIsMalformed(string pageList)
    {
        var book = await Parse(CreateEpub2(pageList, ShortText));

        Assert.That(book.Title, Is.EqualTo("Büchertitel"));
        AssertPageNumber(book, 1, true);
    }

    /// <summary>
    /// Tests malformed EPUB 3 page lists don't prevent the import.
    /// </summary>
    /// <param name="pageList">The malformed page list.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TestCase("<nav epub:type='page-list'/>")]
    [TestCase("<nav epub:type='page-list'><ol><li></li></ol></nav>")]
    public async Task Parse_EstimatesPages_WhenEpub3PageListIsMalformed(string pageList)
    {
        var book = await Parse(CreateEpub3(pageList, ShortText));

        Assert.That(book.Title, Is.EqualTo("Büchertitel"));
        AssertPageNumber(book, 1, true);
    }

    /// <summary>
    /// Tests the estimate is based on the visible text of all chapters and rounded up.
    /// </summary>
    /// <param name="characters">The number of characters in the second chapter.</param>
    /// <param name="expected">The expected page number.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TestCase(EPUBPageNumber.CharactersPerPage, 2)]
    [TestCase(EPUBPageNumber.CharactersPerPage + 1, 3)]
    public async Task Parse_EstimatesPages_FromVisibleText(int characters, int expected)
    {
        // exactly one page, if the markup, the script and the indentation are ignored and the entity is a single character
        var firstChapter = $"<script>{new string('s', 5000)}</script>\n    <p class='text'>{new string('a', EPUBPageNumber.CharactersPerPage - 4)}\n        <b>b</b>&amp;c</p>\n";
        var secondChapter = $"<p>{new string('d', characters)}</p>";

        var book = await Parse(CreateEpub2(string.Empty, firstChapter, secondChapter));

        AssertPageNumber(book, expected, true);
    }

    /// <summary>
    /// Tests the page number stays empty for files without text.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Parse_LeavesPageNumberEmpty_WithoutText()
    {
        var book = await Parse(CreateEpub2(string.Empty, "<div> <img src='page.png'/> </div>"));

        AssertPageNumber(book, null, false);
    }

    /// <summary>
    /// Tests the page number stays empty, if a chapter can't be read.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Parse_LeavesPageNumberEmpty_WhenChapterIsMissing()
    {
        var book = await Parse(CreateEpub2(string.Empty, ShortText, null));

        Assert.That(book.Title, Is.EqualTo("Büchertitel"));
        AssertPageNumber(book, null, false);
    }

    private static void AssertPageNumber(BookDTO book, int? pageNumber, bool isEstimated)
    {
        Assert.Multiple(() =>
        {
            Assert.That(book.PageNumber, Is.EqualTo(pageNumber));
            Assert.That(book.IsPageNumberEstimated, Is.EqualTo(isEstimated));
        });
    }

    private static async Task<BookDTO> Parse(byte[] epub)
    {
        using var stream = new MemoryStream(epub);
        var file = new FormFile(stream, 0, epub.Length, "book", "book.epub");

        return (await new EPUBParser().Parse(file)).Book;
    }

    private static string PageTarget(string label, string? value = null) =>
        $"<pageTarget type='normal' value='{value ?? label}'><navLabel><text>{label}</text></navLabel><content src='c1.xhtml'/></pageTarget>";

    private static byte[] CreateEpub2(string pageList, params string?[] chapters) => CreateEpub(
        "2.0",
        "<item id='toc' href='toc.ncx' media-type='application/x-dtbncx+xml'/>",
        " toc='toc'",
        ("toc.ncx", $"<ncx xmlns='http://www.daisy.org/z3986/2005/ncx/' version='2005-1'><head/><docTitle><text>Büchertitel</text></docTitle><navMap><navPoint id='n1'><navLabel><text>1</text></navLabel><content src='c1.xhtml'/></navPoint></navMap>{pageList}</ncx>"),
        chapters);

    private static byte[] CreateEpub3(string pageList, params string?[] chapters) => CreateEpub(
        "3.0",
        "<item id='toc' href='nav.xhtml' properties='nav' media-type='application/xhtml+xml'/>",
        string.Empty,
        ("nav.xhtml", $"<html xmlns='http://www.w3.org/1999/xhtml' xmlns:epub='http://www.idpf.org/2007/ops'><body><nav epub:type='toc'><ol><li><a href='c1.xhtml'>1</a></li></ol></nav>{pageList}</body></html>"),
        chapters);

    /// <summary>
    /// Helper to create an EPUB file, chapters that are null are missing in the file.
    /// </summary>
    private static byte[] CreateEpub(string version, string tocItem, string spineAttributes, (string name, string content) toc, string?[] chapters)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var items = string.Concat(chapters.Select((_, i) => $"<item id='c{i + 1}' href='c{i + 1}.xhtml' media-type='application/xhtml+xml'/>"));
            var itemRefs = string.Concat(chapters.Select((_, i) => $"<itemref idref='c{i + 1}'/>"));

            AddFile(archive, "META-INF/container.xml", "<container version='1.0' xmlns='urn:oasis:names:tc:opendocument:xmlns:container'><rootfiles><rootfile full-path='content.opf' media-type='application/oebps-package+xml'/></rootfiles></container>");
            AddFile(archive, "content.opf", $"<package xmlns='http://www.idpf.org/2007/opf' version='{version}' unique-identifier='id'><metadata xmlns:dc='http://purl.org/dc/elements/1.1/'><dc:title>Büchertitel</dc:title></metadata><manifest>{tocItem}{items}</manifest><spine{spineAttributes}>{itemRefs}</spine></package>");
            AddFile(archive, toc.name, toc.content);

            for (var i = 0; i < chapters.Length; i++)
            {
                if (chapters[i] is not null)
                {
                    AddFile(archive, $"c{i + 1}.xhtml", $"<html xmlns='http://www.w3.org/1999/xhtml'><head><title>Ignored</title></head><body>{chapters[i]}</body></html>");
                }
            }
        }

        return stream.ToArray();
    }

    private static void AddFile(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(content);
    }
}
