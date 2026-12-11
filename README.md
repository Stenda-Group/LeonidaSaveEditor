<p align="center">
  <img src="docs/banner.svg" alt="Leonida Save Editor" width="100%">
</p>

<p align="center">
  <a href="https://github.com/Stenda-Group/LeonidaSaveEditor/releases/latest"><img alt="Download" src="https://img.shields.io/github/v/release/Stenda-Group/LeonidaSaveEditor?label=download&style=for-the-badge&color=ff3d8b"></a>
  <img alt="Windows" src="https://img.shields.io/badge/Windows-10%20%7C%2011-ff8a5c?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/EN%20·%20FR%20·%20ES%20·%20IT%20·%20RU-ffd166?style=for-the-badge&labelColor=4a1550">
  <a href="LICENSE"><img alt="MIT" src="https://img.shields.io/badge/license-MIT-2de2c9?style=for-the-badge&labelColor=4a1550"></a>
</p>

<p align="center"><b>Open your GTA VI save, see everything at a glance, change what you want.</b><br>
Xbox Series X|S, PlayStation 5 and PC. No install, one file, five languages.</p>

<p align="center">
  <img src="docs/demo.gif" alt="Leonida Save Editor in action" width="92%">
</p>

## What it does

| | |
|---|---|
| 📊 **Summary** | Story and completion, play time for Jason and Lucia, money, distance, highlights, favorites. Read only. |
| 💵 **Money** | Pocket cash, checking and savings accounts. |
| 🏆 **Activity & stats** | The menu stats of the game and 23,000 hidden ones, all with readable names. |
| 🔫 **Weapons** | See what Jason and Lucia carry and where each weapon is (on them, stored, in a vehicle); move a handgun or a knife onto the character, swap suppressors, magazines, sights… give a weapon *(beta)*. |
| 🎒 **Inventory** | Ammo, drinks, food, pocket items: change the amount or add new ones. |
| 🚗 **Garage** | Photos of your cars, replace your personal vehicle with another car from your save, change a parked car’s plate, change parts *(beta)*. |
| 🛡️ **Safe** | A backup copy of your save is made **before every change**. One click opens the backup folder. |

## How to use it

1. **[Download `LeonidaSaveEditor.exe`](https://github.com/Stenda-Group/LeonidaSaveEditor/releases/latest)** and double-click it.
2. Pick your platform. On PC your saves are found by themselves; for Xbox, pick the save folder you copied; for PS5, drop the `SARC0000` (or `memory.dat` for the autosave) from the folder GarlicSaves decrypted.
3. Change what you like, then press **Save**. Close the game first.

> Windows may say the app is from an unknown publisher: click *More info* → *Run anyway*.
> The app needs Microsoft Edge WebView2, already present on Windows 10 and 11.

## Good to know

- **PS5 saves are encrypted by the console.** Decrypt them first (GarlicSaves, or a jailbroken PS5), edit the decrypted file in place, then encrypt the folder back with the same tool before putting it on the console. Leave `chives.dat` next to the save: the tool needs it to encrypt.

- Only **your own saves**: always keep a copy, even if the app makes one for you.
- *Beta* features (giving a weapon, vehicle parts) write things the game has not been seen to accept in every case: try in game before playing for long.
- Not affiliated with Rockstar Games or Take-Two Interactive.


## Credits

Names of stats, items and vehicles: [gta6-hash-database](https://github.com/NotHGM/gta6-hash-database) (MIT).
Vehicle photos: [GTA Base](https://www.gtabase.com/gta-6/vehicles/), used with permission.
Full list in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Code under the [MIT License](LICENSE).
