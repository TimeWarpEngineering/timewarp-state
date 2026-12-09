#region Purpose
// Checks that Test.App.Client follows the TimeWarp.State action, handler and state policies.
#endregion

#region Design
// Uses TimeWarp.State.Policies (NetArchTest) against the test app assembly. Handlers are allowed to be non-public
// (requirePublicHandlers: false) because the test app declares them internal.
#endregion

namespace Architecture_;

public class Should_
{
  public static void FollowActionPolicy()
  {
    Assembly sutAssembly = typeof(Test.App.Client.AssemblyMarker).Assembly;
    PolicyDefinition policyDefinition = Policies.CreateActionPolicy(sutAssembly);
    PolicyResults policyResults = policyDefinition.Evaluate();
    policyResults.ShouldBeSuccessful();
  }
  
  public static void FollowActionHandlerPolicy()
  {
    Assembly sutAssembly = typeof(Test.App.Client.AssemblyMarker).Assembly;
    PolicyDefinition policyDefinition = Policies.CreateActionHandlerPolicy(requirePublicHandlers: false, sutAssembly);
    PolicyResults policyResults = policyDefinition.Evaluate();
    policyResults.ShouldBeSuccessful();
  }
  
  public static void FollowStatePolicy()
  {
    Assembly sutAssembly = typeof(Test.App.Client.AssemblyMarker).Assembly;
    PolicyDefinition policyDefinition = Policies.CreateStatePolicy(sutAssembly);
    PolicyResults policyResults = policyDefinition.Evaluate();
    policyResults.ShouldBeSuccessful();
  }
}
