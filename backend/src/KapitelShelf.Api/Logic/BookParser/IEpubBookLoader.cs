// <copyright file="IEpubBookLoader.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using VersOne.Epub;

namespace KapitelShelf.Api.Logic.BookParser;

/// <summary>
/// Interface for loading an EPUB book.
/// </summary>
public interface IEpubBookLoader
{
    /// <summary>
    /// Open the EPUB book from the given stream.
    /// </summary>
    /// <param name="stream">The input stream.</param>
    /// <returns>The read epub.</returns>
    Task<EpubBookRef> OpenBookAsync(Stream stream);
}
