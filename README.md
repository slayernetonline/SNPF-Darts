# Snpf Darts for VRChat

A multiplayer darts game for VRChat Worlds, built with Unity and UdonSharp. It includes 1v1, 4-player and 8-player game prefabs, plus a copyable spectator stats board.

## Project Setup

- Unity `2022.3.22f1` (see `ProjectSettings/ProjectVersion.txt`).
- Install the VRChat Worlds SDK through VRChat Creator Companion (VCC). This project targets Worlds SDK `3.10.7`; see `Packages/vpm-manifest.json`.
- The VPM manifest also requests the BefuddledLabs Linux VRChat SDK patch packages. Install/configure their authorized VPM source if you need those packages; the package source folders are intentionally not included in this repository.
- Import TextMesh Pro Essentials in Unity using **Window > TextMeshPro > Import TMP Essential Resources**.
- Open the project and allow Unity and UdonSharp to finish importing and compiling.

## Build and Export

Run these Unity menu commands in order:

1. **Snpf Darts > 1. Create U# Program Assets and Compile**
2. **Snpf Darts > 2. Generate Art Assets**
3. **Snpf Darts > 3. Build Prefabs**
4. **Snpf Darts > 4. Create Test Scene** (optional; recreates the test scene from scratch)
5. **Snpf Darts > 5. Export UnityPackage**

The package is written to `Exports/SnpfDarts_v1.unitypackage`. It contains the prefabs and their runtime dependencies, but not editor tooling or the test scene. The Unity package is a release artifact; it is excluded from normal Git history.

See [Assets/SnpfDarts/README.txt](Assets/SnpfDarts/README.txt) for gameplay, controls, prefab placement, spectator-board linking, and troubleshooting.

## Redistribution Status

**Do not publish a release until the third-party asset review is complete.** This source tree currently uses Eurostar font files and generated SDF font assets; confirm that the font licence permits redistribution of both the source fonts and derived font assets, or replace them with a font whose licence allows redistribution. The `ref/` directory also contains supplied font files and a mockup and is excluded from Git.

VRChat SDK packages and the embedded Linux patch source are not included. Install dependencies from their authorized VCC/VPM sources; do not add SDK source folders to this repository. Review all bundled examples and third-party assets and retain required notices.

No root project licence is provided yet. Decide and add a licence for your own code and assets only after the third-party review; do not imply it covers third-party material.

## Verification

`Tools~/CompileCheck` contains a development-only compile check against hand-written API stubs. Passing it checks internal consistency, not the actual Unity or UdonSharp compiler. Run menu step 1 in Unity and check the Console before distributing a build.
