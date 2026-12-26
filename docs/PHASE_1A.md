# Phase 1A · Inspecting one loose texture on Windows

[Issue #3](https://github.com/Gradyglenn41/Anima/issues/3) · [Build and use](../README.md) · [Acceptance checks](../ROADMAP.md#phase-1a)

**Result.** The x64 .NET 10 diagnostic read a virtual-only file under portable MO2 2.5.2 with USVFS 0.5.6.1 using the separate MO2 configuration. A direct launch against the same physical Data directory returned unresolved. No Skyrim process or MO2 extension was needed.

## Host compatibility

The standard apphost exited with 0xC0000005 under MO2 before diagnostic output or a host trace appeared. A fresh build with the [documented .NET CET opt-out](https://learn.microsoft.com/en-us/dotnet/core/compatibility/interop/9.0/cet-support) worked. Reusing the original intermediate directory initially produced an identical executable. The MO2 build configuration isolates intermediate files and sets CETCompat to false. It trades hardware shadow-stack protection for compatibility in that executable. Release keeps the SDK default.

This was a local compatibility test, not a crash dump analysis. Other CPU, Windows and USVFS combinations may behave differently. Retest the normal host after upgrades. No global mitigation or MO2 setting change is required on the user's system.

## Windows checks

The portable test instance had independent configuration, a separate game directory, two local profiles, two synthetic plugins and three test providers. The DDS filenames held short synthetic byte sequences. The command reads bytes without decoding textures. PowerShell provided independent sizes and SHA-256 digests. A directly registered Anima entry exited 0. A second registered command captured stdout and exit codes for the repeated checks and allowed snapshots immediately around Anima.

| Check | Observed result |
|---|---|
| Standalone | A and C each matched the same five-byte reference. B matched a distinct 14-byte reference. Provider and profile remained unknown. |
| Outside MO2 | Physical Data lacked the target. Game mode returned exit 1 with null size and digest. |
| Virtual-only path | With A above B, Anima returned A's five bytes by size and digest. |
| Loose priority | Reversing A and B changed the result to B. The explicit plugin list stayed in its original order. |
| Plugin order | Reversing the two enabled plugins changed the reported order. B's digest stayed fixed. |
| Profile switch | Relaunching under the second profile restored A's digest and the original plugin order. |
| Equal content | Putting C over A left the digest unchanged. The diagnostic made no claim about which provider supplied it. |
| Invalid and unreadable inputs | Invalid roots, traversal and junctions at or below the selected root returned 2. A sharing violation returned 3. |
| Write checks | File inventory, hashes and last-write timestamps in game, mods, profiles and Overwrite matched immediately before and after each captured inspection. |
| Cleanup | MO2 refreshed disposable profile lists and settings outside the inspection intervals. The ordinary plugins.txt content and timestamp stayed unchanged. Overwrite was empty. The isolated instance, profiles, test link and game copy were removed after exit. |

## Limits and implications for 1B

The command reports the bytes a process can read. It cannot authenticate an MO2 session, name a provider or determine the active profile. The optional plugin information consists of starred entries in file order. Implicit masters, archive activation and archive priority remain unverified. No loose result establishes that an asset is new.

Reuse the inspector for explicit directory roots. Keep candidate identity separate from hashes, retain candidate-only paths and verify archive precedence independently before resolving missing loose files. Review reader dependencies and licensing as described in the [0B findings](PHASE_0B.md). No archive, UI or export functionality is included here.
