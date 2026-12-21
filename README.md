# Nema • نما

**Movie and TV folder artwork for Windows Explorer**

[راهنمای فارسی](README.fa.md) · [User guide](docs/guide.md) · [Changes](CHANGELOG.md) · [Development](CONTRIBUTING.md)

Nema gives each movie, show and season its own poster and folder icon. Scan an existing collection or start with a show title and create the season folders from TMDB. You can also use local images and generated artwork entirely offline.

**1.2** · Windows 10 and 11 · .NET Framework 4.8 · English and Persian

## Start

1. Extract the source archive into a writable folder.
2. Run `Start.cmd`. On first use, it builds the app with the Windows C# compiler and runs offline checks.
3. Choose **English** in the top toolbar. Nema remembers the selection.
4. Try **Add folder** on a sample movie, then **Apply posters & icons**. Use **Restore** to undo.

If you have the Windows build artifact from a successful Actions run, extract it and start `Nema.exe` directly.

## Pick a workflow

| Goal | Action | Result |
| --- | --- | --- |
| Style one title | Add folder or drag it in | Editable title, year and artwork preview |
| Organize existing shows | Scan TV library | A row for each detected show and season |
| Start a new series | Create series | A new folder with the seasons listed by TMDB |
| Keep a separate image | Export PNG | A copy independent of the managed artwork |

For example, scanning `D:\Series` with `Drama\Dark (2017)\1080p\S01` and `Drama\Dark (2017)\1080p\S02` should list **Dark**, **S01** and **S02**. The genre and quality folders stay unchanged.

Automatic processing uses the first match. If titles are ambiguous, choose **No**, edit the rows, use **TMDB lookup** and inspect the previews before applying.

## Online artwork

Paste your [TMDB read token or v3 key](https://www.themoviedb.org/settings/api). Choose **Test connection**, then optionally **Save token**. Windows protects saved credentials for the current account. **Forget token** deletes the stored copy. Never include a token in a bug report.

This product uses the TMDB API but is not endorsed or certified by TMDB.

## What changes on disk

Nema creates a PNG, an ICO, a state file and Explorer settings in each selected folder. It temporarily replaces an existing `desktop.ini` and keeps a backup. Leave the managed files in place for **Restore**. Nema does not move your videos. Restoring artwork leaves newly created directories intact.

[File behavior and limitations](docs/guide.md) · [Test coverage](tests/README.md)
