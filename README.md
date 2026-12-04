# Orbital Outpost

I built Orbital Outpost as a small isometric tower defense game. The objective is to protect a reactor on a remote landing site from five waves of incoming drones. Rather than controlling a character in combat, you decide where to place turrets and how to spend a limited budget.

There are seven build pads around a winding enemy route. Turrets automatically aim at drones in range, destroyed enemies earn credits and finishing a wave gives you a bonus for the next wave. Each turret can be upgraded twice, so the player has to balance expanding coverage against improving the towers already built.

## Controls

- Click a build pad or use 1–7 to select one
- B to build a turret
- U to upgrade the selected turret
- Space to start the next wave
- R to restart

The same actions are available through the on-screen buttons.

## Development

I used a waypoint route to move enemies through the map, a distance-based targeting system for the turrets and a wave controller to manage spawning and progression. The resource system rewards good placement, and the larger later waves make upgrades important. I created the terrain, reactor, pads and towers from procedural 3D geometry and used an angled camera so the full route is visible.

## Getting started

Open the project in Unity 2022.3 LTS, then open `Assets/Scenes/Game.unity` and press Play. It runs with Unity's built-in render pipeline and input manager.
