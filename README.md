# Anima

Anima is a planned Windows toolkit for comparing Skyrim Special Edition textures and managing NPC appearance. Its first goal is to let you compare what Skyrim uses today with a mod you have not installed.

**Project status** · The repository foundation is in place. [Phase 0B](https://github.com/Gradyglenn41/Anima/issues/2) tests existing viewers and archive readers on Windows. There is no installable Anima build yet.

## The first workflow

1. Launch Anima from Mod Organizer 2 (MO2) like any other executable. When working outside MO2, choose a base folder.
2. Drop in mod folders or Skyrim SE archives. Compare a texture with the current winner without changing the active profile.
3. Keep the current choice, pick a replacement, or defer the decision. Review related maps together and hide duplicates.
4. Save the project. Build a separate, removable **loose-file override** containing the approved replacements. Reopen it later to review only what changed.

For example, compare three road surfaces, keep the existing stone and replace only the dirt. When a fourth pack arrives, previous decisions should still be there.

## Two workspaces

| Workspace | What you review | Result |
| --- | --- | --- |
| [Materials](ROADMAP.md#materials) | Landscapes, architecture, equipment, flora, creatures and clutter in matched views | A default material and supported seasonal or regional exceptions |
| [Characters](ROADMAP.md#characters) | BodySlide presets, skin sets, hair, eyes, overlays and NPC compatibility | Multiple approved looks, individual choices and distribution preferences for SynthEBD and OBody |

Both workspaces share the catalog, previews and review history. Changing one NPC's skin must never replace everyone's textures.

## Start here

- [Roadmap and tracked work](ROADMAP.md)
- [Windows trial for NIFDiff, TextureCompare and BSA reading](docs/TOOL_TRIAL.md)
- [Development workflow and local checks](AGENTS.md)

The repository is public. Keep personal projects, game files, captures, archives, machine paths and load orders outside Git.
