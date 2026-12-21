# Using Nema 1.2

## Artwork and matching

**Add folder** accepts a single movie or show. Dragging multiple folders adds them individually. **Scan TV library** treats the selected directory as a container of shows. Names such as `S02`, `Season 02`, `فصل دوم` and `۰۲` are recognized within a series. Missing years can remain blank. Each row is editable independently.

The scanner skips hidden and system directories, links and common ancillary folders such as Subs and Extras. Unusual folder names can be mistaken for shows or categories. Clear the list before rescanning. Clearing the list does not change disk contents.

Local artwork is checked in this order.

1. `poster.jpg`
2. `poster.png`
3. `cover.jpg`
4. `folder.jpg`

A season can inherit its series image. Online lookup prefers season artwork when available. Nema draws a season badge and generates a graphic when there is no image. A network error may leave a row unapplied. Check the Status column.

**Create series** uses the TMDB season list, including any gaps in numbering. You may exclude specials. An existing destination is refused. If a folder creation fails midway, rescan the folders already created.

## Storage and recovery

| Location | Purpose |
| --- | --- |
| `%LOCALAPPDATA%\Nema\language.txt` | Preferred interface language |
| `%LOCALAPPDATA%\Nema\token.bin` | Optional DPAPI-protected credential for the current user |
| `.nema-<id>.png` | Generated poster |
| `.nema-<id>.ico` | Explorer icon in six sizes |
| `.nema-state` | Backup identifier and original folder flags |
| `.nema-<id>.bak` | Previous desktop.ini, when present |
| `desktop.ini` | Explorer icon reference |

Online requests include the search title, type, optional year or TMDB ID. Video files and local paths stay on the computer. Artwork is cached in temporary files and cleaned up on normal exit.

To undo a batch, rescan the library, decline automatic processing, check the target rows and click **Restore**. Nema stops if the managed Explorer configuration was changed externally. Preserve the backup if a restore fails. Export a separate PNG before restoring if you want to keep it.

Use a writable local folder and try large icons in Explorer. Press F5 if the icon is stale. Shell caching, network shares, long paths and synchronization software can affect results.
