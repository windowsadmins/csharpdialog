# csharpDialog

A Windows port of [swiftDialog](https://github.com/swiftDialog/swiftDialog) written in C#. csharpDialog provides a powerful command-line utility for creating customizable dialog boxes and notifications on Windows.

## Overview

csharpDialog brings the elegant simplicity of macOS swiftDialog to Windows users, allowing system administrators, developers, and automation scripts to create rich, interactive dialog boxes with minimal effort.

## Features

- **Command-line Interface**: Fully customizable from command-line arguments
- **Rich UI Elements**: Support for custom titles, messages, buttons, icons, images, and videos
- **Multiple Display Modes**: WPF GUI dialogs and console fallback
- **Customizable Appearance**: Colors, fonts, window size, and positioning
- **Timeout Support**: Auto-close dialogs after specified time
- **Markdown Support**: Rich text formatting in messages (planned)
- **Scriptable**: Perfect for automation and administrative scripts
- **Cimian Integration**: First-run device setup with progress monitoring
- **Fullscreen/Kiosk Mode**: Uninterruptible progress display for device deployment
- **Real-time Progress**: Live updates from Cimian software installations

## Architecture

The project is structured as a multi-project solution:

- **csharpDialog.Core**: Shared library with dialog configuration and services
- **csharpDialog.CLI**: Command-line interface application
- **csharpDialog.WPF**: Windows Presentation Foundation GUI components
- **CsharpDialog.App**: Managed Notifications Dialog, the WinUI 3 admin app

## Managed Notifications Dialog

`Managed Notifications Dialog.exe` installs beside `dialog.exe` in `C:\Program Files\csharpDialog` and adds a Start Menu shortcut. It has three tabs:

- **Prefs** shows whether policy sets the authorisation key (marked Managed), the app and CLI versions, and the paths csharpDialog uses, read-only. Every dialog option is a command-line flag; the authorisation key is the one setting, and it comes only from policy, so there is nothing to edit.
- **Run** shows a test dialog (information, progress or alert) by running `dialog.exe` with that preset's flags, unelevated, and streams its output. When policy sets an authorisation key, a key box appears; what you type reaches `dialog.exe` through the `DIALOG_AUTH_KEY` environment variable, never the command line.
- **Logs** reads the CLI's diagnostic log, `%ProgramData%\ManagedNotifications\logs\csharpdialog.log` and its rotated generations, coloured by level.

Pass `--tab run`, `--tab logs` or `--tab prefs` to open on a given tab.

## Installation

### Prerequisites

- .NET 10 SDK to build from source (release packages are self-contained)
- Windows 10/11

### Building from Source

```bash
git clone https://github.com/windowsadmins/csharpdialog.git
cd csharpdialog
dotnet build
```

### Enterprise Environment Setup

For enterprise environments with code signing requirements:

```powershell
# Build and sign with enterprise certificate
.\build.ps1 -All

# Or build and package without signing
.\build.ps1 -Build -Msi -Pkg
```

**Note**: Signing requires the certificate named by the `SIGNING_CERT_CN` environment variable to be in the certificate store. Building the MSI requires `cimipkg` from [cimian-pkg](https://github.com/windowsadmins/cimian-pkg) on `PATH` or in `tools\`.

### Running in Restricted Environments

If executable files are blocked by security policies, run the DLL directly:

```powershell
dotnet "src\CsharpDialog.CLI\bin\Debug\net10.0-windows\dialog.dll" --title "Hello" --message "World"
```

### Usage

A dialog opens in a window by default. `--interactive` shows a text menu in the console instead. Where there is no interactive desktop, such as a service session, a command without `--window`, `--fullscreen`, `--kiosk`, `--firstrun` or `--commandfile` exits 1 with a message.

Basic usage:
```bash
# Simple message dialog
dialog --title "Hello" --message "Welcome to csharpDialog!"

# Confirmation dialog
dialog --title "Confirm Action" --message "Are you sure?" --button1 "Yes" --button2 "No"

# Custom styling
dialog --title "Styled Dialog" --message "Custom colors and fonts" --backgroundcolor "#f0f0f0" --textcolor "#333333" --fontsize 14

# With timeout
dialog --title "Auto-close" --message "This will close in 10 seconds" --timeout 10
```

## Command Line Options

### Basic Flags
| Option | Description | Example |
|--------|-------------|---------|
| `--title` | Window title | `--title "Hello World"` |
| `--message` | Main message content | `--message "Welcome to csharpDialog"` |
| `--button1text` | Primary button label | `--button1text "OK"` |
| `--button2text` | Secondary button label | `--button2text "Cancel"` |
| `--icon`, `-i` | Set dialog icon | `--icon "path/to/icon.png"` |
| `--help`, `-h` | Show help message | `--help` |

### Progress & Status
| Option | Description | Example |
|--------|-------------|---------|
| `--progress` | Show the progress bar and set its percentage (0-100) | `--progress 50` |
| `--progresstext` | Progress description text | `--progresstext "Step 2 of 4"` |

### List Items
| Option | Description | Example |
|--------|-------------|---------|
| `--listitem` | Add list item with status | `--listitem "Item Name,status"` |
| | Status values: `none`, `wait`, `pending`, `success`, `fail`, `error` | `--listitem "Chrome,success"` |

### Display Modes
| Option | Description | Example |
|--------|-------------|---------|
| `--fullscreen` | Fullscreen with blurred background | `--fullscreen` |
| `--kiosk` | Kiosk mode (fullscreen, cannot close) | `--kiosk` |
| `--width` | Set window width (default: 750) | `--width 800` |
| `--height` | Set window height (default: 1000) | `--height 1200` |
| `--centeronscreen` | Center dialog on screen | `--centeronscreen` |
| `--topmost` | Keep dialog on top | `--topmost` |

### Command File
| Option | Description | Example |
|--------|-------------|---------|
| `--commandfile` | Enable live updates via command file | `--commandfile "C:\temp\commands.txt"` |

### Lock / Dismissal Control (swiftDialog parity)
| Option | Description | Example |
|--------|-------------|---------|
| `--button1disabled` | Disable button1; window refuses to close (X, Alt+F4) until `quit`, quit key, timeout, or `button1: enable` | `--button1disabled` |
| `--quitkey` | Single character; Ctrl+\<char\> closes the dialog | `--quitkey 0` |
| `--hidedefaultkeyboardaction` | Suppress Esc/Enter/Alt+F4 dismissal | `--hidedefaultkeyboardaction` |

Use all three together for a non-blocking but undismissable progress window
that only the controlling script can close (via the command file), matching
swiftDialog's locked provisioning dialogs:

```powershell
dialog --window --centeronscreen --topmost --button1text "Please wait" `
  --button1disabled --hidedefaultkeyboardaction --quitkey 0 `
  --commandfile "C:\temp\commands.txt"
```

### Authorisation Key (swiftDialog parity)

An organisation can require every caller to prove it is allowed to put a dialog in front of the user, the way swiftDialog's `AuthorisationKey` does. Set the SHA-256 of a key, as hex, in policy:

| Location | Value | Type |
|---|---|---|
| `HKLM\SOFTWARE\Policies\csharpDialog` | `AuthorisationKey` | `REG_SZ`, hex SHA-256 of the UTF-8 key (case-insensitive) |

Once it is set, a caller supplies the plain key, and any other call shows no window, writes `Key authorisation required` to stderr and the log, and exits **30**:

| Supply the key with | Notes |
|---|---|
| `DIALOG_AUTH_KEY` environment variable | Preferred: an environment variable is not visible in the process list. It wins when both are given. |
| `--key <key>` | Visible to other processes through the command line; use only where an environment variable cannot be set. |

The key is trimmed of surrounding whitespace before hashing. Only the policy key is honoured: an `AuthorisationKey` under `HKCU`, `HKLM\SOFTWARE\csharpDialog` or its `Settings` subkey is ignored and logged, since a value anyone could write would let anyone choose the key. csharpDialog never reads the plain key from a file; keeping it somewhere only the intended callers can read is up to the deployment. With no policy value, nothing changes and `--key` is ignored.

Compute the hash to put in policy:

```powershell
$key = 'your-key'
-join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($key.Trim())) | ForEach-Object { $_.ToString('x2') })
```

A caller passes the key like this:

```powershell
$env:DIALOG_AUTH_KEY = $key
dialog --title "Restart required" --message "Please save your work."
```

### Styling (Legacy)
| Option | Description | Example |
|--------|-------------|---------|
| `--backgroundcolor` | Set background color | `--backgroundcolor "#ffffff"` |
| `--textcolor` | Set text color | `--textcolor "#000000"` |
| `--fontfamily` | Set font family | `--fontfamily "Arial"` |
| `--fontsize` | Set font size | `--fontsize 12` |
| `--timeout` | Auto-close after seconds | `--timeout 30` |

## Quick Reference

### Common Command Patterns

#### Basic Dialog
```powershell
dialog --title "Title" --message "Message" --button1text "OK"
```

#### Progress Dialog
```powershell
dialog --title "Processing" --message "Please wait..." --progress 50 --progresstext "Step 2 of 4"
```

#### List Items
```powershell
dialog --title "Status" --listitem "Item 1,success" --listitem "Item 2,pending" --listitem "Item 3,wait"
```

#### Fullscreen with Blur
```powershell
dialog --fullscreen --title "Important" --message "Fullscreen with Windows 11 blur effect"
```

#### Kiosk Mode (Cannot Close)
```powershell
dialog --kiosk --commandfile "C:\temp\commands.txt" --title "Critical Process"
```

### Command File Syntax

Command files enable real-time updates to dialogs during long-running operations.

#### Add List Item
```
listitem: add, title: Item Name, status: pending, statustext: In progress...
```

#### Update List Item
```
listitem: update, title: Item Name, status: success, statustext: Complete!
```

#### Update Progress
```
progress: 75
progresstext: Processing step 3 of 4...
```

#### Update UI Elements
```
title: New Title
message: Updated message
button1text: Continue
```

#### Enable / Disable Button1 (releases or engages the close lock)
```
button1text: Get Started
button1: enable
```

#### Close Dialog
```
quit
```

### Status Values

- `none` - Gray circle
- `wait` - Orange circle (waiting)
- `pending` - Blue spinning indicator (in progress)
- `success` - Green circle (completed)
- `fail` - Red circle (failed)
- `error` - Red circle (error)

### Exit Codes

- `0` - Button 1 clicked (primary action)
- `2` - Button 2 clicked (secondary action)
- `1` - Error or window closed
- `30` - Key authorisation required

### Logging

Dialog results stay on stdout so scripts can parse them. Errors, warnings and process start/exit are also written to `C:\ProgramData\ManagedNotifications\logs\csharpdialog.log` as `[yyyy-MM-dd HH:mm:ss] LEVEL message`; the file rolls at 5 MB and five generations (`csharpdialog.log.1` to `.5`) are kept.

Earlier builds logged under `ManagedUtilities`. The first run of a new build moves that file and its rotated generations across, so upgrading keeps the history.

### Tips & Best Practices

#### Using Command Files
Always start your command file process in a separate thread:
```powershell
$process = Start-Process dialog -ArgumentList @("--commandfile", "`"$file`"") -PassThru -NoNewWindow
```

#### Fullscreen vs Kiosk
- **Fullscreen**: User can close, shows blurred background
- **Kiosk**: User cannot close it from the title bar or Alt+F4; the button, a `quit` command, the quit key or a timeout closes it (add `--button1disabled` to disable the button), shows blurred background

#### List Item Updates
Match the `title` exactly when updating:
```powershell
Add-Content $file "listitem: add, title: My App, status: wait"
# Later...
Add-Content $file "listitem: update, title: My App, status: success"  # Must match "My App"
```

#### Progress Bar Updates
Set progress first, then progresstext:
```powershell
Add-Content $file "progress: 50"
Add-Content $file "progresstext: Halfway done..."
```

#### Window Sizing
Default height is 1000px (tall), default width is 750px:
```powershell
dialog --width 900 --height 1200  # Custom size
```

### Common Patterns

#### Installation Tracker
```powershell
# Start
Add-Content $file "listitem: add, title: App Name, status: pending"
Add-Content $file "progresstext: Installing App Name..."

# Complete
Add-Content $file "listitem: update, title: App Name, status: success"
Add-Content $file "progress: $percent"
```

#### Multi-Stage Process
```powershell
$stages = @("Stage 1", "Stage 2", "Stage 3")
foreach ($stage in $stages) {
    Add-Content $file "listitem: add, title: $stage, status: pending"
    # Do work...
    Add-Content $file "listitem: update, title: $stage, status: success"
}
```

#### Error Handling
```powershell
try {
    # Do something
    Add-Content $file "listitem: update, title: Task, status: success"
} catch {
    Add-Content $file "listitem: update, title: Task, status: error, statustext: $($_.Exception.Message)"
}
```

## Examples

The `examples` directory contains complete working scripts demonstrating various features:

### Basic Usage
- **basic-message.ps1** - Simple message dialog with title and button
- **progress-bar.ps1** - Progress bar with incremental updates
- **list-items.ps1** - Display list items with status indicators
- **button-actions.ps1** - Multiple buttons with different actions
- **custom-sizing.ps1** - Different window sizes

### Interactive Features
- **command-file-demo.ps1** - Live updates using command file

### Advanced Scenarios
- **fullscreen-mode.ps1** - Fullscreen with blurred background
- **kiosk-mode.ps1** - Locked fullscreen for critical operations
- **software-install.ps1** - Software installation progress tracker
- **onboarding-workflow.ps1** - Complete user onboarding experience

### Specific Use Cases
- **first-run-setup.ps1** - Initial device setup wizard
- **maintenance-mode.ps1** - System maintenance notification
- **policy-enforcement.ps1** - Compliance policy reminder
- **update-notification.ps1** - Software update prompt

### Running Examples

All examples assume csharpDialog is installed at `C:\Program Files\csharpDialog\dialog.exe`.

Run any example with PowerShell:
```powershell
.\examples\basic-message.ps1
```

Or with elevated privileges (for system-level operations):
```powershell
sudo pwsh .\examples\kiosk-mode.ps1
```

## Development

### Building

```bash
dotnet build
```

### Running Tests

```bash
dotnet test
```

### Project Structure

```
csharpdialog/
├── src/
│   ├── CsharpDialog.Core/       # Shared library
│   ├── CsharpDialog.CLI/        # Command-line interface
│   ├── CsharpDialog.WPF/        # WPF GUI components
│   └── CsharpDialog.App/        # Managed Notifications Dialog
├── tests/                       # Unit tests
├── docs/                        # Documentation
└── README.md
```

## Documentation

The [wiki](https://github.com/windowsadmins/csharpdialog/wiki) is published from the [`wiki/`](wiki) folder. Change a page there by pull request; edits made directly on the wiki are overwritten.

## Contributing

We welcome contributions! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines.

### Development Setup

1. Clone the repository
2. Install .NET 10 SDK
3. Open in Visual Studio Code or Visual Studio
4. Run `dotnet restore` to restore packages

## Cimian First-Run Integration

csharpDialog now supports first-run device setup monitoring, similar to how swiftDialog works with Munki on macOS:

```bash
# Auto-launch for first-run scenarios
dialog --autolaunch

# Fullscreen Cimian progress monitoring
dialog --firstrun --cimian --fullscreen --title "Setting up your device"

# Kiosk mode (user cannot close)
dialog --kiosk --cimian --title "Device Configuration"
```

**Workflow:**
1. New Windows device completes OOBE
2. User signs in with Entra ID
3. Your deployment tooling starts `dialog --autolaunch` (the package registers no startup entry), which opens fullscreen
4. Shows real-time progress of Cimian software installations (Chrome, Zoom, PaperCut, etc.)
5. User waits for completion before proceeding

See [Cimian Integration Guide](docs/Cimian-Integration.md) for detailed setup instructions.

## Application Icons

csharpDialog supports displaying application icons in list items. Icons can be loaded from local file paths or URLs.

### Icon Support

- **Repository hosted**: Icons stored alongside packages in deployment repo
- **Cached locally**: Downloaded once, instant loading thereafter
- **Available before install**: Show app icons during installation progress
- **Automatic fallbacks**: Generic icons when specific icons unavailable

### Icon Usage

Icons are specified as the third parameter in list items:
```powershell
# With icon file path
dialog --listitem "Chrome,success,C:\ProgramData\ManagedInstalls\icons\chrome.png"

# Without icon
dialog --listitem "Chrome,success"
```

For complete documentation on icon management, extraction, and best practices, see [Icon Management Guide](docs/Icon-Management.md).

## Roadmap

- [x] Cimian progress monitoring and first-run detection
- [x] Fullscreen and kiosk mode support
- [x] Real-time progress bars and list item updates
- [x] Repository-based icon system with caching
- [ ] Advanced markdown support
- [ ] Form elements (text inputs, dropdowns)
- [ ] Sound notifications
- [ ] JSON configuration files
- [ ] PowerShell module
- [x] MSI installer
- [x] Unit tests
- [ ] Documentation site

## Inspiration

This project is inspired by and aims to provide Windows compatibility with the excellent [swiftDialog](https://github.com/swiftDialog/swiftDialog) project for macOS by [Bart Reardon](https://github.com/bartreardon).

## License

MIT License - see [LICENSE](LICENSE) for details.

## Support

- Create an [issue](https://github.com/windowsadmins/csharpdialog/issues) for bug reports or feature requests

---

*csharpDialog - elegant dialog boxes for Windows*
