# Coding MCP Server

This repository contains a minimal Model Context Protocol (MCP) server written in C# that serves
code conventions from markdown files.

## Conventions directory
By default, the server reads markdown files from the `conventions/` directory. You can override
this directory with the `--conventions-dir` argument.

```bash
dotnet run -- --conventions-dir=conventions
```

## MCP methods
The server supports the following JSON-RPC methods over stdio:

- `initialize`: returns server info and resource capabilities.
- `resources/list`: lists available markdown files as MCP resources.
- `resources/read`: reads the contents of a markdown file given a `uri`.
- `shutdown`: acknowledges shutdown.

### Resource URIs
Resources are exposed with a `convention:///` URI scheme. For example:

```
convention:///general.md
```
