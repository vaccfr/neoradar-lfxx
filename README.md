# neoradar-lfxx

NeoRadar packages for the French vACC, built from the French vACC Controller Pack
([vaccfr/Sector-Files](https://github.com/vaccfr/Sector-Files)), the CoFrance maps and the GNG
AIRAC data.

TO BE USED SOLELY ON THE VATSIM NETWORK - NOT TO BE USED FOR REAL WORLD AVIATION PURPOSES

## Packages

One package covers all of France. It is built from the French vACC military GNG sector file
(`LFFM`), which holds every French FIR:

| Package | FIRs | Provider URL |
| --- | --- | --- |
| `LFXX` | Paris, Reims, Brest, Bordeaux, Marseille, plus the military airfields | `https://pkg.neoradar.app/lfxx` |

NeoRadar is used for approach and below for now. The package has the converted sector file, the
approach (CCA/EGA) and AVISO ASRs as NeoRadar profiles (the centre displays and login profiles
are left out), the CoFrance maps, and three radar systems:

- **`neoirma`**: a stripless IRMA for every other approach, and the ground look for every AVISO.
- **`cdg`**: the Paris-CDG approach, with CoFrance's Paris-CDG track colours and letters.
- **`orly`**: the Paris-Orly approach: neoIRMA's tags with CoFrance's Paris-Orly track colours
  and letters.

The systems before this change are kept in [backup/](backup/README.md).

## 4-Flight UI theme

The package ships [4-Flight](shared/package/themes/4-Flight.json), a NeoRadar 0.5 interface theme
after the French 4-Flight HMI (VOPS manual rev M) in CoFrance's colours. The title bar is
4-Flight's light Global Menu: the clock first, then the menu, windows and profile tabs; on the
right the session, the filters, the level filter, the transition altitude and the range last. The
windows and dialogs are 4-Flight's dark slate ones with black frames and monospace titles. It
changes the client's interface only, not the radar systems.

Every system of the package suggests it, so it is drawn as soon as the package loads, unless the
controller has chosen another theme in General Settings, Appearance, or pinned one to the system.
To go back to it, choose **Use the system's theme** there. See
[the maintainer guide](docs/maintaining.md#the-4-flight-theme) for what it is made from and its limits.

## CoFrance Light plugin

The package also ships the CoFrance Light plugin (`cofrance-light.nrplugin`, source in
[plugins/cofrance-light](plugins/cofrance-light)), the first part of a CoFrance for NeoRadar. It
draws 4-Flight's Global Menu as a bar over the top of the radar: the UTC clock, the Surveillance,
Setup, OPSUP, Flight data, Tools and Status menus, the CWP mode and OEs, pending coordinations, the
chat, the VFR, GND and PRIM filter buttons, the level filter with Default, See ALL and the speed
vector with its unit. A click on a field opens its list, the mouse wheel
steps it, and the bar follows every change made elsewhere (a hotkey, another profile tab). It needs
a NeoRadar with plugin SDK 0.1.4 or later. It is in the package's `plugins` folder but not in its
manifest, so it does not load with the package: add it by hand in Plugin Settings.

With the plugin, choose the **4-Flight CoFrance Light** theme in General Settings, Appearance: it is
4-Flight with the client's own clock, tabs, filters, level, transition altitude and range hidden
from the title bar, which keeps the menu, the window buttons, the pin and the session. Without the
plugin, keep **4-Flight**, which the systems suggest. The plugin's menu entry, **CoFrance Light top
bar** in the Insets & Plugin Windows menu, hides or shows the bar.

## Documentation

- **[Maintainer guide](docs/maintaining.md)**: the AIRAC update, releasing, building locally,
  changing tags, maps or profiles, and what each build warning means.
- [diffs/README.md](diffs/README.md): patching upstream files before conversion.
- [transforms/README.md](transforms/README.md): text replacements in copied files.

## Never commit

GNG sector files (`.sct`, `.ese`), built packages (`build/`, `dist/`, zips), `server-dataset.json`
and airways databases. The sector data is licensed: it lives only in the private
`vaccfr/data-sectorfiles` repo. `.gitignore` covers these and the Validate workflow fails if one is
tracked.
