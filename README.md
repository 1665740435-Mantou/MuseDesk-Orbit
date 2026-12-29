# MuseDesk Orbit — Open-source Windows multi-account manager for Muse

Manage as many [Muse](https://muse.ai/) accounts as you need from one Windows dashboard. Each account has its own Chrome profile, so you can stay signed in to several accounts at once. **Select all** across pages, open and tile up to nine windows at a time, or **close a whole group** without deleting your saved accounts.

**[Download for Windows x64](https://github.com/1665740435-Mantou/MuseDesk-Orbit/releases/latest)** · [Avatar packs](#bring-your-own-avatar-pack) · [Build from source](#build-from-source) · [GPL-3.0-only](LICENSE)

![The MuseDesk dashboard with four accounts selected across two pages, color labels, masked email fields and sample landscape avatars](docs/accounts.png)

## Get started

1. Use Windows 10 or 11 x64 with .NET Framework 4.8 and Google Chrome installed in a standard location.
2. Download the Windows ZIP from Releases, extract it, and run `MuseDesk.exe`. The executable is unsigned. You can also build it locally.
3. Start with the original nine slots. Click **Add account** in the lower left to create another one. The display name is optional. Adding a slot leaves Chrome closed.
4. Click **Open** on a card to sign in on the Muse website. Click a name or label to edit it. Enter saves and Esc cancels.
5. Use the arrows or Page Up and Page Down to browse nine cards per page. Press Ctrl+F to find an account by name, label or number. Email addresses are excluded from search.

**Upgrading to 2.6.2** — Close the old manager, extract the new ZIP and run the new `MuseDesk.exe`. You can leave your Muse windows open. The new version reads your saved accounts and reuses their Chrome profiles. New accounts receive consecutive numbers starting at 10. There is no fixed account limit. Storage and performance depend on your PC.

## Find an account by number

Press **Ctrl+F** and enter `#1` or `#01` to find only account 01. Likewise, `#10` finds account 10 even if you also have 100 and 1001. Full-width input such as `＃０１` works too. On the **Open** tab, a closed account will have no result.

Leave off the hash to search for part of a number, name or label. For example, `1` can match 01, 10 and 11. Text labels such as `#work` remain searchable.

Searching preserves previous selections. To replace them with the current result, click **Select all**. Check the selected numbers before using a batch action.

## Manage windows in batches

**To close every open Muse window**, clear the search, choose the **Open** tab, click **Select all**, then **Close selected**. Review the account numbers and confirm. This works across all pages, including parked windows. Save unfinished work first.

**To open one page**, click **Select page** at the bottom, then **Open & tile**. For a custom group, check individual cards on any page.

Manual selections follow you across pages, searches and tabs. **Select all** and **Select page** each replace the previous selection. The nine-window limit applies to opening and tiling. You can select and close larger groups.

### Window behavior

The footer shows the total selected across pages. If opening or restoring a group would put more than nine windows on screen, MuseDesk minimizes just enough windows outside the group, starting with the highest number. Minimized windows stay signed in and still use memory. The limit applies to operations in MuseDesk. Windows can still be restored manually from the Windows taskbar.

| Control | Behavior |
| --- | --- |
| **Select all** | Select every account in the current tab or search across all pages. Use **Ctrl+A** outside text fields. Click **Deselect all** or press Esc to clear the selection. |
| **Select page** | Select only the cards on the current page, up to nine. |
| **Close selected** | Review account numbers, then ask Chrome to close those open or parked windows. Closed accounts stay saved. Windows outside the selection stay open. |
| **Open & tile** | Open the selected accounts, reuse existing windows, and tile them in slot order on the manager’s monitor. |
| **Tile open** | Arrange selected windows that are already open. With no selection, arrange all open Muse windows. When more than nine are running, arrange only visible ones or select a group. |
| **Park** | With one to nine selected, open or minimize them in the background. With more than nine selected, minimize only those already open. With no selection, minimize all open Muse windows. |
| **Restore** | Bring a parked window back without starting a second one. |
| **Profile titles** | Show an avatar and name over recognized Muse title bars. Click to switch to Chrome titles. |
| **Eye icon** | Reveal or hide every email row. Saved email addresses start hidden each time you run the app. |

### How Close selected works

Select one or more accounts, then click **Close selected**. MuseDesk scans for open and parked windows again, even if the last scan failed. Changes to a page title during loading or chat no longer block the action. A double-click leaves the confirmation dialog open for review.

Check the account numbers before you confirm. MuseDesk verifies each window again and skips any window that was replaced after the dialog opened. It also skips accounts with multiple Chrome windows in the same profile or a missing or mismatched Windows app ID. If a profile has extra windows, close those first and try again.

Chrome may ask you to save changes or keep a window open. MuseDesk never force-quits Chrome. Check the result before leaving your computer.

Press Esc on the dashboard to clear the selection. In the search box, Esc clears the search first. Closing MuseDesk leaves Chrome windows running and removes the custom titles. Chrome may keep you signed in for next time.

## Bring your own avatar pack

Click **Avatar pack** and drop in a folder or ZIP. You can also use **Choose folder** or **Open ZIP**. Keep the original pack in place. MuseDesk reads the selected location at startup and when you click **Reload**.

![Avatar pack dialog with a local ZIP, matched account count and file naming rules](docs/avatar-pack.png)

For a pack that works with any account names, use the slot number as the filename, such as `01.png`, `09.png`, `10.jpg` or `125.png`. To follow a name when you move it between slots, name the file after the account instead.

| File | Match |
| --- | --- |
| `Blue_Hour.png` | A card named **Blue Hour**, **blue-hour**, or **BlueHour** |
| `03.jpg` | Slot 03 when no name matches |
| `3.bmp` | Slot 03 when neither a name nor `03` matches |

- Matching uses the local display name. It ignores case, spaces, underscores and hyphens. Changing a name updates its match immediately.
- Folders are read at the top level. ZIPs may contain nested folders. ZIP entries are read in memory. For duplicate keys, the first readable file in ordinal path order wins.
- Use PNG, JPG, JPEG or BMP files, up to 100 images, 12 MiB and 20 megapixels per image, and 128 MiB total. Keep archives under 1,000 entries. Unmatched cards use the built-in gradient icons.
- Click an avatar to choose a pack image or browse for a file. Drag and zoom, then click **Save crop** to pin it to that slot. **Default** followed by **Save crop** pins the gradient icon. **Auto** clears the override immediately and resumes matching.
- **Disconnect** forgets the pack location and leaves the original files and pinned crops intact.

The illustrated landscapes in the screenshots are generated by the preview tests. No avatar pack is bundled with the application.

## Local data and privacy

MuseDesk stores its files under `%LOCALAPPDATA%\MuseDesk\`.

| File or directory | Contents |
| --- | --- |
| `Profiles\01`, `Profiles\02`, … | Chrome-managed sessions, cookies and site data |
| `names.xml` | Display names, colored labels, optional plain-text emails and manually saved crops |
| `avatar-pack.txt` | Location of the connected folder or ZIP |
| `title-style.txt` | Title bar preference |

Emails are optional labels you type yourself. The eye hides only the email rows in the manager. Check names, labels, title bars and browser content before sharing a screenshot. Keep the data directory private.

MuseDesk uses Windows Management Instrumentation to identify Chrome processes with the matching profile paths and Windows APIs to arrange their windows. Sign-in happens in Chrome. Separate Chrome profiles share the same Windows user account.

## Build from source

Run these commands from the repository root in PowerShell on Windows. The build uses the C# compiler and WPF libraries in the 64-bit .NET Framework installation.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\MuseDesk.exe
```

### Preview and integration checks

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Preview
Start-Process -FilePath .\Preview.exe -Wait
Get-Content .\qa.log
```

The preview draws sample landscapes and exercises avatar matching, persistence, editing, email masking, search and cross-page selection with up to 1,001 test accounts. It writes screenshots and a fresh `qa.log` in the working directory. Failures write `error.txt`.

Optional checks open up to 11 real Chrome windows with a local test page and separate test profiles. Run them on an interactive Windows desktop with enough space for a 3 × 3 grid. The batch check verifies cancellation, closing a mix of visible and parked windows, preserving unselected windows and closing 11 windows across pages. Read `qa.log` after each run.

```powershell
Start-Process -FilePath .\Preview.exe -ArgumentList batch -Wait
Get-Content .\qa.log
Start-Process -FilePath .\Preview.exe -ArgumentList frames -Wait
Get-Content .\qa.log
```

The optional `native-close` check opens the live Muse website in a separate Chrome test profile. Leave it signed out. The check verifies window identity as titles change, recovery from a failed scan, double-click behavior and protection for an ordinary Chrome window in the same profile.

```powershell
Start-Process -FilePath .\Preview.exe -ArgumentList native-close -Wait
Get-Content .\qa.log
```

## License

Copyright 2026 [1665740435-Mantou](https://github.com/1665740435-Mantou). Released under the [GNU General Public License version 3 only](LICENSE).

MuseDesk is an independent project. It is unaffiliated with Meta and Google. Their names and trademarks belong to their respective owners.
