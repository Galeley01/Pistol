# Pistol

First-person revolver range. Unity 6000.0.37f1. One scene: `Assets/_Project/Scenes/Pistol.unity`.

Talk with the maintainer in Russian. Write code, comments and commit messages in English.

## Look here

Game code is `Assets/_Project/Scripts`. Profiles (recoil, aim, grip, spin, ammo, acoustics) are ScriptableObjects under `Assets/_Project`. The revolver prefab is `Assets/_Project/Weapons/Revolver/Revolver.prefab`.

Do not search `Library/`, `Logs/`, `Assets/Plugins`, `Assets/ThirdParty`, or `PackageCache`. Those are the editor cache and vendored plugins.

Blender sources live in `Art/` on this machine only. They are not in git. The game uses the exported FBX under `Assets/_Project`.

## How a feature is put together

Script on the prefab, numbers in a profile asset, reference assigned in the Editor. Example: `RevolverSpin` reads `CylinderSpinProfile` (`Revolver_Spin.asset`). Do not hand-edit prefab or scene YAML. Do not re-run a `Pistol/…` setup menu unless asked. Those menus rewrite assets.

Scene blocks, already named: `Floor`, `Wall Left`, `Wall Left Far`, `Platform`, `Block Old` (the old 1 m cube, inactive). Props already in the scene: `Box`, `TWall`, `Car`, and the targets under `target range`.

## Git

Repository: `Galeley01/Pistol`. Push with `git push origin`. The remote is already SSH.

Do not change `user.name` or `user.email`. The author already set in this clone is the one that signs the commit.

Leave `Assets/_Project/Settings/DebugSettings.asset` unstaged unless the change is a new field. Live toggles (live fingers, infinite ammo, aim point) stay local.

Edit Mode tests live in `Assets/_Project/Tests`. Run them in the Editor opened on this project. Another Unity project is often open in the same Editor version. Do not close it unless asked.
