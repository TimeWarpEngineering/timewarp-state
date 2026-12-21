#region Purpose
// Builds the --from file `dev ci` hands to `ganda repo ci-note write`: the stage ids, the tool versions CI
// compares, and the packed nupkgs with their sha256.
#endregion

#region Design
// Pure so the unit tests link it (tests/timewarp-state-tests). JSON is written with Utf8JsonWriter because the
// dev CLI publishes AOT and reflection serialization is off there. Keys are written in ordinal order.
// StageIds is the list scripts/ci-fast-path-gate.ps1 requires; change both together. `dev ci` writes a note
// only after every stage passed, so every id is "pass" (ganda accepts "fail", but a failed run has no
// fast-path use and writes nothing).
// Rid is "<os>-<arch>" from the running process (linux-x64 on the ubuntu runner and on a WSL box), built the
// same way as the gate's RuntimeInformation.OSArchitecture mapping, so the two compare exactly. A non-linux RID never takes the fast path.
// The Chromium revision is the one Playwright's browsers.json (copied into the e2e test output) asks for;
// scripts/e2e-build.cs installs that revision before the tests run, so it is the revision that ran.
// why: task 150, no-signing override (Steven 2026-11-17), unsigned note from timewarp-ganda 660

// The chromium revision in Playwright's browsers.json text, or null when absent or unreadable.
#endregion

namespace DevCli.Commands;

internal sealed record CiNotePackage(string Name, string Sha256);

internal static class CiNoteInput
{
  internal static readonly string[] StageIds = ["assert-version-ssot", "build", "test", "e2e", "verify-samples"];

  internal const string SdkTool = "sdk";

  internal const string RidTool = "rid";

  internal const string PlaywrightTool = "playwright";

  internal const string ChromiumTool = "chromium";

  internal static string CurrentRid()
  {
    string os =
      OperatingSystem.IsLinux() ? "linux"
      : OperatingSystem.IsMacOS() ? "osx"
      : OperatingSystem.IsWindows() ? "win"
      : "unknown";
    string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
    return $"{os}-{arch}";
  }

  internal static string BuildJson(IReadOnlyDictionary<string, string> tools, IReadOnlyList<CiNotePackage> packages)
  {
    ArgumentNullException.ThrowIfNull(tools);
    ArgumentNullException.ThrowIfNull(packages);

    using MemoryStream memoryStream = new();
    using (System.Text.Json.Utf8JsonWriter utf8JsonWriter = new(memoryStream))
    {
      utf8JsonWriter.WriteStartObject();

      utf8JsonWriter.WriteStartObject("stages");
      foreach (string stage in StageIds.Order(StringComparer.Ordinal))
      {
        utf8JsonWriter.WriteString(stage, "pass");
      }

      utf8JsonWriter.WriteEndObject();

      utf8JsonWriter.WriteStartObject("tools");
      foreach (KeyValuePair<string, string> keyValuePair in tools.OrderBy(keyValuePair => keyValuePair.Key, StringComparer.Ordinal))
      {
        utf8JsonWriter.WriteString(keyValuePair.Key, keyValuePair.Value);
      }

      utf8JsonWriter.WriteEndObject();

      utf8JsonWriter.WriteStartArray("packages");
      foreach (CiNotePackage ciNotePackage in packages.OrderBy(ciNotePackage => ciNotePackage.Name, StringComparer.Ordinal))
      {
        utf8JsonWriter.WriteStartObject();
        utf8JsonWriter.WriteString("name", ciNotePackage.Name);
        utf8JsonWriter.WriteString("sha256", ciNotePackage.Sha256);
        utf8JsonWriter.WriteEndObject();
      }

      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteEndObject();
    }

    return System.Text.Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  internal static string Sha256Hex(string path)
  {
    using FileStream fileStream = File.OpenRead(path);
    return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(fileStream));
  }

  internal static string? ReadChromiumRevision(string browsersJson)
  {
    try
    {
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(browsersJson);
      if (!jsonDocument.RootElement.TryGetProperty("browsers", out System.Text.Json.JsonElement browsers)
          || browsers.ValueKind != System.Text.Json.JsonValueKind.Array)
      {
        return null;
      }

      foreach (System.Text.Json.JsonElement browser in browsers.EnumerateArray())
      {
        if (browser.TryGetProperty("name", out System.Text.Json.JsonElement name)
            && name.GetString() == "chromium"
            && browser.TryGetProperty("revision", out System.Text.Json.JsonElement revision))
        {
          return revision.GetString();
        }
      }

      return null;
    }
    catch (System.Text.Json.JsonException)
    {
      return null;
    }
  }
}
