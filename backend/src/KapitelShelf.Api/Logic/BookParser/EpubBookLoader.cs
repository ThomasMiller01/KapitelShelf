// <copyright file="EpubBookLoader.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using VersOne.Epub;

namespace KapitelShelf.Api.Logic.BookParser;

/// <summary>
/// Implementation of the EPUB book loader.
/// This is necessary to make the EPUBParser testable.
/// </summary>
public class EpubBookLoader : IEpubBookLoader
{
    /// <inheritdoc/>
    public Task<EpubBookRef> OpenBookAsync(Stream stream) => EpubReader.OpenBookAsync(stream);
}
