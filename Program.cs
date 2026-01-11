using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol;
using ModelContextProtocol.Server;

var conventionsDir = ResolveConventionsDirectory(args);
Directory.CreateDirectory(conventionsDir);

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMcpServer(serverOptions =>
{
    serverOptions.ServerInfo = new ServerInfo("coding-mcp-server", "1.0.0");
});

builder.Services.AddSingleton<IResourceProvider>(new ConventionResourceProvider(conventionsDir));

var host = builder.Build();
await host.RunAsync();

static string ResolveConventionsDirectory(string[] args)
{
    const string flag = "--conventions-dir=";
    var match = args.FirstOrDefault(arg => arg.StartsWith(flag, StringComparison.OrdinalIgnoreCase));
    var value = match is null ? "conventions" : match[flag.Length..];
    return Path.GetFullPath(value);
}

sealed class ConventionResourceProvider : IResourceProvider
{
    private readonly string _conventionsDirectory;

    public ConventionResourceProvider(string conventionsDirectory)
    {
        _conventionsDirectory = conventionsDirectory;
    }

    public Task<IReadOnlyList<Resource>> ListResourcesAsync(CancellationToken cancellationToken)
    {
        var resources = Directory.EnumerateFiles(_conventionsDirectory, "*.md", SearchOption.AllDirectories)
            .Select(path =>
            {
                var relative = Path.GetRelativePath(_conventionsDirectory, path).Replace(Path.DirectorySeparatorChar, '/');
                return new Resource(
                    new Uri($"convention:///{relative}"),
                    Path.GetFileNameWithoutExtension(path))
                {
                    Description = $"Code conventions from {relative}",
                    MimeType = "text/markdown"
                };
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<Resource>>(resources);
    }

    public Task<ResourceContents?> ReadResourceAsync(Uri uri, CancellationToken cancellationToken)
    {
        var relative = ResolveRelativePath(uri);
        if (relative is null)
        {
            return Task.FromResult<ResourceContents?>(null);
        }

        var fullPath = Path.GetFullPath(Path.Combine(_conventionsDirectory, relative));
        if (!fullPath.StartsWith(_conventionsDirectory, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ResourceContents?>(null);
        }

        if (!File.Exists(fullPath))
        {
            return Task.FromResult<ResourceContents?>(null);
        }

        var content = File.ReadAllText(fullPath, Encoding.UTF8);
        var contents = new TextResourceContents(uri, content)
        {
            MimeType = "text/markdown"
        };

        return Task.FromResult<ResourceContents?>(contents);
    }

    private static string? ResolveRelativePath(Uri uri)
    {
        if (!string.Equals(uri.Scheme, "convention", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return uri.AbsolutePath.TrimStart('/');
    }
}
