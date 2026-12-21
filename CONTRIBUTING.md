# Development

Use Windows with .NET Framework 4.8. Run `build.cmd` after source changes. The launcher reuses an existing binary. For IDE work, open `Nema.csproj` with a current .NET SDK and the .NET Framework 4.8 targeting pack. Run `dotnet build Nema.csproj -c Release` to check the SDK build.

Keep source compatible with C# 5 so the Framework compiler can build it without additional tools. Save C# files as UTF-8 with BOM, and batch files with CRLF line endings.

| File in src | Responsibility |
| --- | --- |
| Program.cs | Startup and offline test mode |
| MainForm.cs | Windows Forms UI and user actions |
| Media.cs, LibraryScanner.cs | Name parsing and recursive discovery |
| TmdbClient.cs | Search, series plans and artwork retrieval |
| PosterRenderer.cs | PNG artwork and multi-resolution ICO encoding |
| FolderIcon.cs | Explorer configuration, backup and restore |
| Preferences.cs | Language and account-scoped credential storage |

Add an offline regression case in [SmokeTests.cs](tests/SmokeTests.cs) for changed behavior. Use temporary folders and synthetic credentials. Verify the [manual checklist](tests/README.md) for user-facing changes. Include both languages for new strings.

The Windows workflow builds and tests the project on pushes, pull requests and manual runs. Its artifact contains an executable, checksum and documentation. No token is required. Publishing a release is a separate action.
