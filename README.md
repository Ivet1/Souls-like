# Souls-like 3D Action Prototype (Unity)

A 3D Souls-like action prototype built in Unity with C#, featuring player movement, combat, lock-on camera, enemy AI behaviors, and a dragon boss encounter.

## Key Features & Systems
- **Player & Combat:** Movement, dodging/rolling with invincibility frames, sword hit detection, and health, stamina, and mana stats.
- **Enemy AI & Boss:** Generic enemy state logic (`EnemyBrain`), bear AI (`BearBrain`), and dragon boss mechanics including melee/area attacks and lingering ground fire.
- **Camera & UI:** Target lock-on camera system, health/stamina HUD, and game over flow.
- **Audio:** Scene background music and a 3D spatial audio component (`EnemyAudio`) prepared for enemy integration.

## Documentation
- Technical architecture PDF: [Project Documentation](docs/Souls_like.pdf)

## Project Structure Notes
- Custom C# gameplay scripts, prefabs, and scene configuration are structured alongside third-party/prebuilt Unity assets.
- Auto-generated Unity folders (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`) are excluded via `.gitignore`.
