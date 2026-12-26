# RR-delivery-09 by gpt-6.3-astra (reviewer-codex)

RR-delivery-09 Uphold

The cached beta.26 package confirms absolute worktree paths in the CodeView records of `TimeWarp.State.dll` and all three bundled analyzer assemblies. `pack-command.cs:91–97` supplies no CI build property.

The prior receipt incorrectly states that Roslyn ignores `PathMap` for PDB paths. Decompiling SDK 11.0.101’s `Microsoft.CodeAnalysis.CommonCompiler` shows `WithPdbFilePath(PathUtilities.NormalizePathPrefix(pdbFilePath, Arguments.PathMap))`. `Microsoft.Managed.Core.targets:215,280–300` enables deterministic source mapping for CI builds. The proposed remedy is supported. Verify every packed DLL for leaked worktree paths. Byte-for-byte reproducibility of the entire package remains unverified.


Status: complete
