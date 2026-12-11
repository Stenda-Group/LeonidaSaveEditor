# Changelog

## 1.5.0 — 2026-12-11

- **Replace your personal vehicle** with another vehicle from your save (for example a car you left in town): the personal vehicle takes its model, parts and plate, and stays parked where the old one was. Tested in game on PC: the game spawns it, shows it on the map and keeps it in its next save.
- **Fix: plates of vehicles out in the world could not be changed for real.** Tested in game, the personal vehicle and the vehicles left in town got their old plate back at the next save. Their plate is now shown read-only; a parked vehicle's plate can still be changed.

## 1.4.0 — 2026-12-11

- **New look:** a save header (mission, platform, date, play time, total money) on every page, pill tabs with the pending-change count, and a Summary that opens on "What do you want to change?" with one card per section.
- **Garage search:** search by model or plate, filter personal vehicles or those left in town; bigger photos.
- The save bar floats and lights up when changes are pending.
- **Fix:** a save whose money is already above the editor's limit (e.g. $2,000,000 in savings) can be edited again; the existing amount is kept as it is.

## 1.3.1 — 2026-12-11

- **PS5 saves decrypted by GarlicSaves now open.** They are the plain save data (no container): the editor reads and writes them as they are, and shows the save's title and date from `chives.dat`.
- **Fix: checking money above $100,000 was put where the game can't spend it.** The editor added Family Savings' big boxes to the checking account; it now uses checking's own boxes ($15,000, $85,000, $400,000, $1,500,000), as the game does.
- Extra cash rows the game never spends (left by other tools) no longer count in the balance, and are emptied when the money is edited.
- An empty wallet (cash at 0) no longer stops the money page. When both Lucia and Jason have an empty wallet, cash stays at 0 and the editor says why.

## 1.3.0 — 2026-12-11

- **PlayStation 5:** open and edit a decrypted PS5 save, a manual save (`SARC0000`) or the autosave (`memory.dat`). The autosave keeps its fixed 2 MiB size. Decrypt and re-encrypt it with GarlicSaves or a jailbroken PS5.

## 1.2.0 — 2026-12-11

- **Fix: the game now accepts the edited save.** Every change (money included) was ignored in game because the container header kept the old checksums. The editor now rewrites the 296-byte save header and bumps the save time, so *Continue* loads the edited save.
- **Weapons know where they are:** on the character, stored, or in a vehicle. Each weapon opens in its own window with its location and its attachments.
- A handgun, a knife or a tool can be moved onto the character (it shows up in the weapon wheel) or stored. The game only lets the character carry small weapons: a long gun stays stored, and the editor says so.
- A given weapon is added to the character's real weapon list, with the location chosen.
- Inventories are named after their character (Lucia, Jason).

## 1.1.0 — 2026-12-11

First public release.

- **One file:** the app is a single `LeonidaSaveEditor.exe`, nothing to install (Windows 10/11, 64-bit).
- **Summary** redesigned, read only: story and completion rings, play time split between Jason and Lucia, total wealth, distance, highlights by theme, favorites, garage, inventory and save file details.
- **Statistics:** every stat now has a readable, translated name (animals, food, drinks, weapons, vehicles, places…), not only the 393 shown in the game menu.
- **Weapons:** see the weapons each inventory holds, change their parts (suppressor, magazine, sights…), give a weapon (beta).
- **Garage:** vehicle photos, and parts of known models can be changed (beta).
- Home screen: the title stays readable on the sunset.
- Version number shown under the logo.

## 1.0.0

- Xbox Series X|S and PC (LarpCity) saves: money, stats, inventory, characters, plates, advanced editor.
- Automatic backup before every write.
- English, French, Spanish, Italian, Russian.
