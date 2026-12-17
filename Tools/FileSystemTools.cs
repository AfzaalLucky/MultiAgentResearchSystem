using System.Text.Json;

namespace MultiAgentAI.Tools;

/// <summary>Resolves tool-provided relative paths against a sandbox root, rejecting any escape attempt.</summary>
public class WorkspaceOptions
{
    public string RootPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "workspace");

    public string Resolve(string relativePath)
    {
        Directory.CreateDirectory(RootPath);
        var root = Path.GetFullPath(RootPath);
        var full = Path.GetFullPath(Path.Combine(root, relativePath));

        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Path '{relativePath}' escapes the workspace sandbox.");
        }

        return full;
    }
}

public class FileReadTool(WorkspaceOptions workspace) : IAgentTool
{
    public string Name => "file_read";

    public string Description => "Reads the text contents of a file inside the shared workspace. Path is relative to the workspace root.";

    public IReadOnlyDictionary<string, JsonElement> Properties { get; } = new Dictionary<string, JsonElement>
    {
        ["path"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Relative path to the file, e.g. 'src/Program.cs'" }),
    };

    public IReadOnlyList<string> Required => ["path"];

    public Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var relativePath = input.GetProperty("path").GetString() ?? throw new ArgumentException("Missing 'path'.");
        var fullPath = workspace.Resolve(relativePath);

        if (!File.Exists(fullPath))
        {
            return Task.FromResult($"Error: file '{relativePath}' does not exist in the workspace.");
        }

        return File.ReadAllTextAsync(fullPath, cancellationToken);
    }
}

public class FileWriteTool(WorkspaceOptions workspace) : IAgentTool
{
    public string Name => "file_write";

    public string Description => "Writes text content to a file inside the shared workspace, creating directories as needed. Path is relative to the workspace root.";

    public IReadOnlyDictionary<string, JsonElement> Properties { get; } = new Dictionary<string, JsonElement>
    {
        ["path"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Relative path to the file, e.g. 'src/Program.cs'" }),
        ["content"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Full text content to write to the file" }),
    };

    public IReadOnlyList<string> Required => ["path", "content"];

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var relativePath = input.GetProperty("path").GetString() ?? throw new ArgumentException("Missing 'path'.");
        var content = input.GetProperty("content").GetString() ?? string.Empty;
        var fullPath = workspace.Resolve(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, content, cancellationToken);

        return $"Wrote {content.Length} characters to '{relativePath}'.";
    }
}

public class ListFilesTool(WorkspaceOptions workspace) : IAgentTool
{
    public string Name => "list_files";

    public string Description => "Lists files inside the shared workspace, optionally under a relative subdirectory.";

    public IReadOnlyDictionary<string, JsonElement> Properties { get; } = new Dictionary<string, JsonElement>
    {
        ["path"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Relative subdirectory to list; '.' for the workspace root" }),
    };

    public IReadOnlyList<string> Required => [];

    public Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var relativePath = input.TryGetProperty("path", out var p) ? p.GetString() ?? "." : ".";
        var fullPath = workspace.Resolve(relativePath);

        if (!Directory.Exists(fullPath))
        {
            return Task.FromResult($"Error: directory '{relativePath}' does not exist in the workspace.");
        }

        var entries = Directory.EnumerateFileSystemEntries(fullPath)
            .Select(e => Path.GetRelativePath(fullPath, e))
            .OrderBy(e => e, StringComparer.OrdinalIgnoreCase);

        return Task.FromResult(string.Join("\n", entries));
    }
}
