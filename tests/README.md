# Offline verification

Run `build.cmd` at the repository root on Windows. The script compiles a console test host and runs it against a disposable directory before compiling the desktop app. A nonzero exit code means a check failed.

The suite covers Persian and English season names, nested folders, TV search response mapping, season zero, nonconsecutive seasons, Windows filename cleanup, token header formatting with synthetic values, DPAPI round trips, ICO frames, PNG visibility and restoration with and without an existing desktop.ini.

For a manual pass, create a temporary library containing "Drama\Example (2021)\1080p\S01" and "Drama\Example (2021)\1080p\Season 02". Scan the library without a token. Expect the title and two seasons. Apply artwork, refresh Explorer, then restore and check that all original files remain. Switch languages and reopen the app. Use a personal TMDB token only for a separate, local online test.
