# Anima

Anima is a planned visual toolkit for Skyrim Special Edition. It brings NPC appearance management and texture comparison into one application. Both workspaces share the same asset catalog, previews and review history.

**Status** • Design and tool evaluation. The repository contains the plan and a reproducible trial for existing tools. There is no installable Anima build yet.

## Two workspaces, one project

| Workspace | What you can plan | How choices are used |
|---|---|---|
| **Characters** | Categorize BodySlide presets, compare skin sets on the same NPC, review hair, eyes and overlays, and record compatibility rules. | Keep several compatible looks. Prepare NPC distribution preferences for SynthEBD and OBody. |
| **Materials** | Compare landscapes, architecture, equipment, flora, creatures and clutter. Inspect textures alone, on their meshes and in matched game views. | Choose a default material and, when supported, a seasonal or regional exception. Prepare a removable Mod Organizer 2 (MO2) override. |

**Example.** Compare two stone finishes on one farmhouse, then see how the chosen stone meets the road in winter. In the same project, compare two skin sets on one NPC under the same light. The stone can have one default. Both skin sets can stay in the approved pool for different characters.

Skin selection belongs in Characters. Selecting a skin for one NPC must never replace the default textures for everyone else.

## Start here

1. Read the [roadmap](ROADMAP.md) for the intended workflow and milestones.
2. Run the [NIFDiff and TextureCompare trial](docs/TOOL_TRIAL.md) before building a custom viewer or forking either project. The first decision is how much existing software can handle.

Keep game assets, mod archives, generated previews, machine-specific paths and personal load orders local. Use synthetic examples or assets with redistribution permission in public contributions.
