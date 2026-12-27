#region Purpose
// Check embedded debug symbols in every packed DLL for local paths.
#endregion

#region Design
// The portable PDB and its embedded sources use separate compression layers.
// Razor directives can retain local paths even when the document names are mapped.
// After the MPDB signature, the PDB and embedded sources both use a little-endian
// size followed by deflated data. A zero size marks uncompressed source text.
#endregion

namespace TimeWarp.State.Packaging.Tests;

internal static class PackageSymbols
{
  private static readonly Guid EmbeddedSourceKind = new("0E8A571B-6926-466E-B4AD-8AB04611F5FE");

  internal static void AssertEmbeddedSymbols(ZipArchiveEntry dllZipArchiveEntry, string repoRoot)
  {
    using Stream stream = dllZipArchiveEntry.Open();
    using MemoryStream memoryStream = new();
    stream.CopyTo(memoryStream);
    ReadOnlySpan<byte> bytes = memoryStream.GetBuffer().AsSpan(0, (int)memoryStream.Length);
    AssertNoLocalPath(bytes, repoRoot, dllZipArchiveEntry.FullName);

    memoryStream.Position = 0;
    using PEReader peReader = new(memoryStream);
    DebugDirectoryEntry debugDirectoryEntry = peReader.ReadDebugDirectory()
      .SingleOrDefault(candidateDebugDirectoryEntry => candidateDebugDirectoryEntry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
    debugDirectoryEntry.Type.ShouldBe(DebugDirectoryEntryType.EmbeddedPortablePdb, dllZipArchiveEntry.FullName);
    using MemoryStream pdbMemoryStream = new(memoryStream.GetBuffer(), debugDirectoryEntry.DataPointer, debugDirectoryEntry.DataSize);
    using BinaryReader binaryReader = new(pdbMemoryStream);
    binaryReader.ReadBytes(4).AsSpan().SequenceEqual("MPDB"u8).ShouldBeTrue(dllZipArchiveEntry.FullName);
    byte[] pdb = ReadPayload(binaryReader);
    AssertNoLocalPath(pdb, repoRoot, dllZipArchiveEntry.FullName);
    using MetadataReaderProvider metadataReaderProvider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdb));
    MetadataReader metadataReader = metadataReaderProvider.GetMetadataReader();
    metadataReader.Documents.Count.ShouldBeGreaterThan(0, dllZipArchiveEntry.FullName);
    foreach (DocumentHandle documentHandle in metadataReader.Documents)
    {
      string name = metadataReader.GetString(metadataReader.GetDocument(documentHandle).Name);
      Normalize(name).ShouldNotContain(Normalize(repoRoot), customMessage: dllZipArchiveEntry.FullName);
      foreach (CustomDebugInformationHandle customDebugInformationHandle in metadataReader.GetCustomDebugInformation(documentHandle))
      {
        CustomDebugInformation customDebugInformation = metadataReader.GetCustomDebugInformation(customDebugInformationHandle);
        if (metadataReader.GetGuid(customDebugInformation.Kind) == EmbeddedSourceKind)
        {
          using BinaryReader sourceBinaryReader = new(new MemoryStream(metadataReader.GetBlobBytes(customDebugInformation.Value)));
          AssertNoLocalPath(ReadPayload(sourceBinaryReader), repoRoot, $"{dllZipArchiveEntry.FullName} embedded source {name}");
        }
      }
    }
  }

  private static byte[] ReadPayload(BinaryReader binaryReader)
  {
    int size = binaryReader.ReadInt32();
    Stream stream = binaryReader.BaseStream;
    if (size == 0)
    {
      return binaryReader.ReadBytes(checked((int)(stream.Length - stream.Position)));
    }

    using DeflateStream deflateStream = new(stream, CompressionMode.Decompress, leaveOpen: true);
    byte[] payload = new byte[size];
    deflateStream.ReadExactly(payload);
    return payload;
  }

  private static void AssertNoLocalPath(ReadOnlySpan<byte> bytes, string repoRoot, string location)
  {
    foreach (string path in new[] { repoRoot, Normalize(repoRoot) }.Distinct(StringComparer.Ordinal))
    {
      bytes.IndexOf(Encoding.UTF8.GetBytes(path)).ShouldBe(-1, location);
      bytes.IndexOf(Encoding.Unicode.GetBytes(path)).ShouldBe(-1, location);
    }
  }

  private static string Normalize(string path) => path.Replace('\\', '/');
}
