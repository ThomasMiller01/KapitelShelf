// <copyright file="ProcessWrapper.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Diagnostics;

namespace KapitelShelf.Api.Utils;

/// <summary>
/// The process wrapper.
/// </summary>
public class ProcessWrapper(Process process) : IProcess
{
    private readonly Process process = process;

    /// <inheritdoc/>
    public bool HasExited => this.process.HasExited;

    /// <inheritdoc/>
    public void Kill(bool entireProcessTree) => this.process.Kill(entireProcessTree);
}
