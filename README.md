# Pistol

A first-person revolver on a small shooting range. Open the folder in Unity 6000.0.37f1 and play `Assets/_Project/Scenes/Pistol.unity`.

## Controls

- WASD move, mouse look, Shift sprint, Space jump, C crouch, Q and E lean
- Left mouse fire. With the cylinder open, left mouse spins it
- Right mouse aim, R reload (also closes the cylinder), Alt inspect
- T reset targets, H switch item, Esc pause
- Keys 2 and 3 toggle the debug panels. Key 4 switches the range blocks back to white

## Layout

`Assets/_Project/Scripts` is the game. Tunable numbers live in profile assets (`Pistol/Profiles/…` in the Project window), not in the scene. `Art/` is local Blender work and is not in the repository.

The range blocks in the scene are `Floor`, `Wall Left`, `Wall Left Far`, `Platform` and the inactive `Block Old`.

## Git

Remote: `Galeley01/Pistol`. Push with `git push origin` over the SSH remote already configured in the clone. Keep the git author this clone already has.
