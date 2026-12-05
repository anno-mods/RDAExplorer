# RDA Explorer

The RDA Explorer is a Windows Application that can read and save the RDA file format used in Anno 1404, 2070, 2205 and 1800.

You can download the latest version here: [Releases](../../releases)

If you encounter any bugs, please let me know by creating an issue. Pull requests are also welcome :)

# Building and testing

Clone with submodules (`git clone --recurse-submodules`) and use the .NET 8 SDK.
The core library, `Unrda`, and `FileDBTool` are portable. The GUI applications
require Windows and use WPF with native Windows dialogs.

```sh
dotnet build RDAExplorer.sln -c Release
dotnet test tests/RDAExplorer.Tests/RDAExplorer.Tests.csproj -c Release
dotnet test lib/AnnoRDA/AnnoRDA.Tests/AnnoRDA.Tests.csproj -c Release
```

On Linux or macOS, build the portable projects individually, or cross-compile
the solution with `-p:EnableWindowsTargeting=true`. Windows is required to run
and manually check the GUI applications.

On Windows, run `./scripts/Create-Release-Build.ps1` in PowerShell to publish
self-contained applications and create `build/RDAExplorer-<version>-win-x64.zip`.
Use `-Runtime win-x86` or `-Runtime win-arm64` for another Windows architecture.
Each application has its own folder in the archive and includes its runtime.
No separate native zlib DLL is required.

The console extractor accepts an archive and an output directory:

```sh
dotnet run --project src/Unrda -- archive.rda output-directory
```

# Reading archives from streams

```csharp
using var stream = File.OpenRead("archive.rda");
using var reader = new RDAReader();
reader.ReadRDAFile(stream, leaveOpen: true);
byte[] contents = reader.rdaFolder.GetAllFiles()[0].GetData();
```

The input must be readable and seekable. Reading starts at offset zero.
Keep the reader and stream alive while accessing entries: file data is read lazily.
The reader owns the stream by default; `leaveOpen: true` keeps it open when the
reader is disposed or archive parsing fails. Invalid arguments are rejected before
ownership transfers. Dispose the current archive before loading another one.

Invalid compression headers, corrupt or missing checksums, and decompressed size
mismatches throw `InvalidDataException`. Errors identify the affected file,
directory block, or memory-resident block. Failed decompression never produces
zero-filled replacement data. Extraction decompresses an entry before opening its
destination, so a decompression error preserves any existing destination file.

# Maintenance sources

This branch cherry-picks changes from
[magicalcookie/RDAExplorer](https://github.com/magicalcookie/RDAExplorer)
(`39c5fd3`, `88737c0`: framework and dialog migration) and
[oliversaggau/RDAExplorer](https://github.com/oliversaggau/RDAExplorer)
(`1232657`, `092820d`: built-in zlib and stream input).
Oliver's framework migration (`28693ee`) is omitted because it overlaps with
anno-mods' existing portable core and the migration already cherry-picked above.
Follow-up commits add build compatibility, strict decompression errors, explicit
stream ownership, regression tests, and release packaging.
It preserves anno-mods' portable core, console extractor, and resource disposal.
The AnnoRDA submodule is pinned to magicalcookie's .NET 8 migration (`93993c9`).
`Directory.Build.targets` keeps the assertion API required by that submodule's
existing tests without modifying the submodule checkout.

# Related projects

- [Anno 1800 Mod Loader](https://github.com/xforce/anno1800-mod-loader)

    "The one and only mod loader for Anno 1800, supports loading of unpacked RDA files, XML merging and Python mods."

# Contributing

If you are not a programmer, you can contribute to the project by [creating an issue](../../issues) to let me know what's broken or what you are missing.<br/>
If you are a programmer, you can find more information [in the wiki](../../wiki/Contributing).

# License

See LICENSE.txt or COPYING file in the respective subdirectories.

This project is not affiliated in any way with Ubisoft.<br />
Anno 2070, Anno 2205, Anno 1800, Ubisoft and the Ubisoft logo are trademarks of Ubisoft Entertainment in the US and/or other countries. Anno, Blue Byte and the Blue Byte logo are trademarks of Ubisoft GmbH in the US and/or other countries.
