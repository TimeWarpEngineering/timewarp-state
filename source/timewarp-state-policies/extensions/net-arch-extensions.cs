#region Purpose
// Shouldly assertions for NetArchTest results (ShouldBeSuccessful on TestResult and PolicyResults).
#endregion

#region Design
// Failure messages list the policy, rule and failing type names, so a test failure says exactly which convention
// was broken.
#endregion

namespace TimeWarp.State.Policies.Extensions;

public static class NetArchExtensions
{
  public static void ShouldBeSuccessful(this TestResult testResult)
  {
    testResult
      .IsSuccessful
      .ShouldBeTrue(string.Join('\n',testResult.FailingTypes.Select(t => t.FullName)));
  }

  public static void ShouldBeSuccessful(this PolicyResults resultsPolicyResults)
  {
    ArgumentNullException.ThrowIfNull(resultsPolicyResults);
    
    resultsPolicyResults.HasViolations.ShouldBeFalse(BuildMessage(resultsPolicyResults));
    return;

    string BuildMessage(PolicyResults policyResults)
    {
      StringBuilder stringBuilder = new();
      
      foreach (PolicyResult? policyResult in policyResults.Results.Where(r =>!r.IsSuccessful))
      {
        stringBuilder.AppendLine();
        stringBuilder.Append("Policy Name:");
        stringBuilder.AppendLine(policyResults.Name);
        stringBuilder.Append("Description:");
        stringBuilder.AppendLine(policyResults.Description);
        stringBuilder.Append("Rule Name: ");
        stringBuilder.AppendLine(policyResult.Name);
        stringBuilder.Append("Rule Description: ");
        stringBuilder.AppendLine(policyResult.Description);
        stringBuilder.AppendLine("Failing Types: ");
        stringBuilder.AppendLine(string.Join('\n', policyResult.FailingTypes.Select(t => t.FullName)));
      }
      return stringBuilder.ToString();
    }
  }
}
