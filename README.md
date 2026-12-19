# Lezo Hub

A Windows desktop Hub prototype for running OasisBot sessions in account tabs. Each tab launches a separate OasisBot process and hosts its main window; the Hub does not implement a bot-command bridge.

## Current prototype

- C# / .NET 8 WinForms, x86, with AntdUI controls for the Hub shell.
- Add account tabs with an OasisBot executable, profile, account, and character.
- Launch OasisBot with its supported `--profile`, `--account`, and `--character` arguments.
- Reparent the bot's main Windows window into its tab using Win32 window-hosting APIs.
- Save account definitions under `%LOCALAPPDATA%\LezoHub\accounts.json` (no passwords are stored).
- Require a distinct profile per OasisBot installation for concurrent sessions to reduce shared-config collisions.

## Build on Windows

Install the .NET 8 SDK and the .NET 8 Desktop Runtime (x86) for framework-dependent runs. From the repository root:

```powershell
dotnet restore .\src\LezoHub\LezoHub.csproj
dotnet run --project .\src\LezoHub\LezoHub.csproj
```

To publish a 32-bit build:

```powershell
dotnet publish .\src\LezoHub\LezoHub.csproj -c Release -r win-x86 --self-contained false
```

The first proof-of-concept needs Windows and an OasisBot build to validate embedding, focus, DPI, and modal dialogs. Embedding is experimental until tested against the actual bot release.
