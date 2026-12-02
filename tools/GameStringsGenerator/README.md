# GameStringsGenerator

Dev-only tool that fills in `RemnantSaveGuardian/locales/GameStrings.<lang>.resx` with the
translations Remnant 2 itself uses. It is not part of the solution or the shipped app.

## Requirements

- .NET 10 SDK
- Remnant 2 installed (found automatically through Steam, or pass `--game`)
- The game's pak AES key. The `.locres` translation files live in the encrypted `.pak` files.
  Never commit the key: pass it on the command line, through `REMNANT2_AES_KEY`, or from a file
  named `aes.key` (ignored by git).

## Usage

From the repository root:

```bash
dotnet run --project tools/GameStringsGenerator -- --aes-file aes.key --report gamestrings-report.tsv
```

| Option | Meaning |
|---|---|
| `--aes <hex>` / `--aes-file <path>` | AES key (or set `REMNANT2_AES_KEY`) |
| `--game <dir>` | Remnant 2 install folder, if it isn't found via Steam |
| `--locales <dir>` | Folder containing `GameStrings*.resx` (default: `RemnantSaveGuardian/locales`) |
| `--report <file>` | TSV showing how each entry was resolved, and which weren't |
| `--keep-existing` | Only add missing translations; never overwrite existing ones |
| `--skip-english` | Don't touch the neutral (English) `GameStrings.resx` |
| `--dry-run` | Print the summary without writing files |
| `--pin-locations <dir>` | Instead of translating, pin location entries to the game's keys from the saves in this folder (repeatable; see below) |
| `--pin-assets` | Also pin entries matched by asset to the key they matched (see below) |

Review the result with `git diff` before committing.

### Pinning locations

Every zone in a world save stores its name as an `FText`, which includes the game's own
localization key for it. Pinning copies that key into the entry's comment in `GameStrings.resx`:

```xml
<data name="TheGreatBole" xml:space="preserve">
  <value>The Great Bole</value>
  <comment>loc:[]27B1F166401A1E65EB8F21AF34BD5B88</comment>
</data>
```

A pinned entry is translated with exactly that key (report method `pinned`) instead of being matched
by name or English text. Pinning needs neither the AES key nor the game, only save files:

```bash
dotnet run --project tools/GameStringsGenerator -- --pin-locations "%USERPROFILE%/Saved Games/Remnant2/Steam/<id>"
```

It reads every `save_*` file and backup in the folder. Locations missing from `GameStrings.resx` are
added with their English name (update `GameStrings.Designer.cs` afterwards), and `game.json` names
that are spelled differently from the save's (e.g. "Dark Conduit") are pinned when their English
text is exactly a zone's name. An entry whose English differs from the zone's name is reported and
left unpinned, since its key may also name something else (e.g. `AlepsisTaura` is the boss too).
Saves only contain the zones a world rolled, so pinning from more saves covers more locations.

### Pinning asset matches

An asset match (step 1 below) only works while the resx English is close to the game's, so if the
game renames an item (e.g. "Shield Breaker" became "Shielded Strike"), the match fails and the entry
keeps its old translations. `--pin-assets` pins each asset match to the key it found, so later runs
follow the game's key even when its English changes. An asset often holds several keys with the same
English (such as an item's name and its pickup text); one is pinned only if it gives the same
translation as before in every language, so pinning never changes a translation. The run prints any
entry it couldn't pin. Use it when new items have been added to `GameStrings.resx`.

## How it works

The neutral `GameStrings.resx` (English) is the list of entries. For each one:

0. **Pinned key.** If the entry's comment is `loc:[namespace]key`, that key is used. Method: `pinned`.
1. **Asset match.** If a game asset has the same file name as the resx key (for example
   `Amulet_AbrasiveWhetstone.uasset`), the tool scans its raw bytes for localization keys and
   picks the one whose English text matches the resx value. A small edit distance is allowed here,
   so typos in the resx English (such as "Rupture Canon") still match. Report method: `asset` / `asset~`.
2. **Text match.** Otherwise it looks up the resx English value in the game's English `.locres`,
   preferring exact matches and otherwise ignoring only case and whitespace. Method: `text` / `text~`.
   This is less certain than an asset match: the same English word can mean different things.
3. The matched key is translated with each language's `Remnant2.locres`. If several keys share the
   same English text, the most common translation wins; ties are left alone.
4. The neutral `GameStrings.resx` is updated too, with the game's own English text. Because
   matching only allows small differences, this fixes spelling, capitalization and punctuation
   (e.g. "Rupture Canon" → "Rupture Cannon") without renaming anything. The English names are
   also used to build wiki links, so check that changed names still match wiki page titles.

Each run also tidies the files:

- **Key casing.** Resx lookups are case-sensitive and the app looks items up by their game asset
  name, so a key that matches a game asset except for case is renamed to the game's casing in every
  file (e.g. `Ring_LighthouseKeepersRing` → `Ring_LightHouseKeepersRing`). Update
  `GameStrings.Designer.cs` to match, or let Visual Studio regenerate it. Pinned keys are never
  renamed, so pin a key whose casing must stay as it is (e.g. the `NightWeaver` event, which
  `game.json` spells differently from the game's `Nightweaver` asset).
- **Duplicates.** Repeated entries, including names that differ from an English key only in case,
  are collapsed into one, keeping a non-empty value. A single translation whose name differs from
  the English key only in case is renamed to match, since it would otherwise never be found.

Keys that aren't in the English file can't be checked this way, so every key a translation uses
should also be in `GameStrings.resx`. Location names (`game.json` `subLocations` values, or names read
from the save file) are looked up by a key made from the English name: each word capitalized, with
spaces and punctuation removed (`LocationKeys.FromName`), e.g. "Tower of the Unseen" →
`TowerOfTheUnseen`. When a new location appears, run `--pin-locations` on a save that has it: that
adds the key with its English name and pins it, and the next run fills in the translations.

Entries whose English value contains `{placeholders}` are skipped. Entries the game has no text for,
or that can't be matched (mostly location and event names the app made up), keep their
hand-written translations. The game's Traditional Chinese (`zh-Hant`) localization is only partial,
so most of that file stays hand-maintained.

No `.usmap` mappings file is needed, because assets are scanned as raw bytes rather than fully
parsed.
