#region Purpose
// Reads an assembly's metadata (title, versions, company, commit hash, commit URL/date, repository URL) into an
// AssemblyInfo object, for example for an about page.
#endregion

#region Design
// Lazy properties over assembly attributes, so nothing is read until asked. The commit hash comes from the
// InformationalVersion '+' suffix; CommitDate and RepositoryUrl come from AssemblyMetadata entries.
// TimeWarp.Build.Tasks writes UTC, including values without a trailing Z.

// Initializes a new instance of the AssemblyInfo class
// using the specified assembly to extract metadata attributes.
// The assembly from which to extract metadata attributes.
// Gets the value of a specific metadata attribute by key.
// The key of the metadata attribute to retrieve.
// The value of the metadata attribute if found; otherwise, null.
// Direct properties for common assembly attributes
// Custom properties for commit and repository information
// Last 6 characters of the commit hash
// Gets the commit date stored in the assembly's metadata, if available.
// The commit date in string format, or null if not available.
#endregion

namespace TimeWarp.State.Plus.Extensions;

public static class AssemblyExtensions
{
  public static AssemblyInfo GetAssemblyInfo(this Assembly assembly) => new(assembly);
}

public class AssemblyInfo
{
  private readonly Assembly Assembly;
  private AssemblyCompanyAttribute AssemblyCompanyAssemblyCompanyAttribute => Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()!;
  private readonly Dictionary<string, string?> Metadata;

  public AssemblyInfo(Assembly assembly)
  {
    Assembly = assembly;
    Metadata = assembly
      .GetCustomAttributes<AssemblyMetadataAttribute>()
      .ToDictionary(keySelector: assemblyMetadataAttribute => assemblyMetadataAttribute.Key, elementSelector: assemblyMetadataAttribute => assemblyMetadataAttribute.Value);
  }

  private string? GetMetadata(string key) => Metadata.GetValueOrDefault(key);

  public uint? AlgorithmId => Assembly.GetCustomAttribute<AssemblyAlgorithmIdAttribute>()?.AlgorithmId;
  public string? Title => Assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title;
  public string? Description => Assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;
  public string? Configuration => Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;
  public string? Company => Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;
  public string? Product => Assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
  public string? Copyright => Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
  public string? Trademark => Assembly.GetCustomAttribute<AssemblyTrademarkAttribute>()?.Trademark;
  public string? Culture => Assembly.GetCustomAttribute<AssemblyCultureAttribute>()?.Culture;
  public string? Version => Assembly.GetName().Version?.ToString();
  public string? FileVersion => Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
  [UsedImplicitly] public string? InformationalVersion => 
    Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
  public string? NeutralResourcesLanguage => 
    Assembly.GetCustomAttribute<NeutralResourcesLanguageAttribute>()?.CultureName;
  public string? ClsCompliant => Assembly.GetCustomAttribute<CLSCompliantAttribute>()?.IsCompliant.ToString();
  public string InternalsVisibleTo => 
    string.Join
      (separator: ", ", Assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(internalsVisibleToAttribute => internalsVisibleToAttribute.AssemblyName));
  public string? DelaySign => Assembly.GetCustomAttribute<AssemblyDelaySignAttribute>()?.DelaySign.ToString();
  public string? KeyFile => Assembly.GetCustomAttribute<AssemblyKeyFileAttribute>()?.KeyFile;
  public string? KeyName => Assembly.GetCustomAttribute<AssemblyKeyNameAttribute>()?.KeyName;

  public string? CommitHash => InformationalVersion?.Split('+').Skip(1).FirstOrDefault();

  public string? ShortHash => CommitHash?[^6..];
  public string? CommitUrl => !string.IsNullOrEmpty(CommitHash) && !string.IsNullOrEmpty(RepositoryUrl) ? $"{RepositoryUrl.TrimEnd('/')}/commit/{CommitHash}" : null;

  public DateTime? CommitDate
  {
    get
    {
      string? commitDateString = GetMetadata("CommitDate");
      const DateTimeStyles dateTimeStyles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
      if (DateTime.TryParse(commitDateString, CultureInfo.InvariantCulture, dateTimeStyles, out DateTime commitDate))
      {
        return commitDate;
      }
      return null;
    }
  }

  public string? RepositoryUrl => GetMetadata("RepositoryUrl");
}
