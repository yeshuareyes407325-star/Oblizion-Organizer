<img width="605" height="706" alt="image" src="https://github.com/user-attachments/assets/48059578-c6e9-4fee-960d-28b8122e637a" />﻿# Oblizion Organizer (v1.0)

A lightweight, safety-first Windows desktop utility for automatically organizing files into folders based on customizable rules.

## Features
- **Custom Sorting Rules:** Route files by extension into subfolders, relative paths (`..\Archive`), or any folder/drive on your PC.
- **Recursive Scanning:** Optional subfolder scanning with built-in safeguards to prevent infinite loops.
- **Auto-Watch Mode:** Monitors your target folder in real time from the system tray and waits for locked/downloading files (`.crdownload`, `.part`, `.tmp`) to finish before moving them.
- **Safety First:**
  - **Dry-Run Preview:** See exactly where every file will go before anything moves.
  - **One-Click Undo:** Revert your last batch organization.
  - **Zero Overwrites:** Automatically renames duplicate filenames instead of overwriting or deleting files.
  - **Graceful Error Handling:** Skips locked or open files without aborting the rest of the batch.

## Download
Go to the **[Releases](../../releases)** page and download `OblizionOrganizer.exe`.

> **Note on Windows SmartScreen:** Because v1.0 is an unsigned indie executable, Windows Defender SmartScreen may show a warning on first launch. Click **More info** -> **Run anyway**. You can also inspect the full source code in this repository or build it yourself using the .NET 8 SDK.

## Building from Source
1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download).
2. Clone the repository and run:
   ```bash
   dotnet build -c Release

## License
This project (v1.0) is licensed under the [GNU General Public License v3.0](LICENSE).
