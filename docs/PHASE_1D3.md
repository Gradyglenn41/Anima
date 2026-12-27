# Phase 1D.3 · Large collection trial

[Owner review · #27](https://github.com/Gradyglenn41/Anima/issues/27) · Windows x64 · Based on the [corrected approval and build workflow](PHASE_1D2.md).

## A · Representative collection

The main workload used **2,812 real DDS files, 2,510 distinct paths and 1,379 sets** across 14 independent candidates. Together the inputs occupied 9,077,030,752 bytes (8.45 GiB of file content). The separate loose baseline added 355 files (1,294,960,776 bytes), comprising 274 selected vanilla archive members and the 81 Northern Roads maps. This was a controlled baseline for measuring replacement and restoration. It does not reproduce a live load order.

| Candidate sample | DDS | Sets | MiB |
| --- | ---: | ---: | ---: |
| Northern Roads 1.3.1 | 81 | 46 | 563.7 |
| Nordic Northern Roads 2K, Terrain Helper 2.6 | 99 | 45 | 325.3 |
| Complex Parallax for Northern Roads 2K 1.02 | 10 | 9 | 53.3 |
| Northern Roads PBR | 159 | 85 | 508.5 |
| Seasonal Landscapes | 325 | 204 | 1,219.7 |
| Landscapes – Cathedral Concept 3.0.1 | 179 | 126 | 707.7 |
| Atlantean Landscape Complete 2K 1.7.5 | 297 | 129 | 1,345.1 |
| Vanaheimr Landscapes AIO PBR | 443 | 237 | 1,529.1 |
| Majestic Mountains | 25 | 18 | 216.8 |
| Enhanced Landscapes | 11 | 11 | 13.7 |
| Noble Skyrim full performance edition 5.5.0 | 1,077 | 569 | 1,869.4 |
| Myrkvior Trees SSE 1.5 | 62 | 47 | 145.3 |
| aMidianBorn Book of Silence SE 1.9.1, iron armor | 17 | 9 | 42.7 |
| Tempered Skins for Males, dressed 2.05 | 27 | 17 | 116.3 |

Counts describe disposable samples, not entire downloads. Names and variants came from installed package names, metadata where available and the terrain trial inventory. No verified Vyrthlan package was found in the permitted collections. Vanaheimr is a separate candidate. Seasonal foliage and ground alternatives retained their distinct names. Seasons remained off.

Paths were compared case-insensitively using their original relative names. Grouping the viewer's recognized companion suffixes yields **200 paths** and **113 set keys** supplied by more than one candidate. A shared path is only a potential conflict until the bytes are checked. Per-provider set counts therefore overlap. Large world LOD collections, unrelated installer options and generic road replacements were excluded from the sample.

### What actually overlaps Northern Roads

The reference was Skyrim-2 Phase 2N.24 Build D, including Northern Roads and its Fixes and Optimization mesh replacements. Blended Roads assets and plugin were excluded. No trial plugin was activated. A read-only scan of printable DDS references in 129 replacement meshes found 179 distinct paths. The Northern Roads plugin supplied 55, including terrain trail variants. Ten occurred in both, for 224 distinct references. Of the 81 supplied road maps, 57 appeared in meshes, 31 in the plugin and 80 in the union. This is positive reference evidence only. A string scan cannot prove reachability, material assignment, seasonal selection or an in-game winner.

| Candidate | Shared with 81 supplied maps | In reference union | Interpretation |
| --- | ---: | ---: | --- |
| Nordic | 78 | 80 | Two further paths target dependencies. The remaining 19 have no match in this scan. |
| Complex Parallax | 10 | 10 | Two mesh matches and ten plugin matches. Trail variants share dependencies. |
| Northern Roads PBR | 0 | 0 | These paths need matching material routing or mesh support. |
| Noble | 0 | 100 | Shared environmental dependencies can affect road objects and unrelated objects together. |

A matching dirt or stone map is a real replacement opportunity. A trail variant with a shared normal may look incomplete under filename grouping. Never rename a PBR map or seasonal sibling to force a match. Keep shader and mesh requirements visible when assessing compatibility.
