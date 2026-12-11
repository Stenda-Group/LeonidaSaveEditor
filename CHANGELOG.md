# Changelog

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
