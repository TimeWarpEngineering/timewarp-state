#region Purpose
// Proves the generated clone deep-copies state graphs with the rules StateTransactionBehavior relies on:
// ignored members keep constructor values, and graphs are independent.
#endregion

#region Design
// Server-side unit coverage. The browser (single-threaded WASM) proof is the CloneTestPage and CounterPage E2E
// tests, which run the same cloner in a real browser on net11.
#endregion

namespace CloneGraphTests;

public class Should_
{
  public void Copy_Public_And_Private_Fields()
  {
    var sample = new Sample(privateValue: 7) { Name = "a", Numbers = [1, 2, 3] };

    Sample? cloneSample = sample.Clone();

    cloneSample.ShouldNotBeNull();

    cloneSample.ShouldNotBeSameAs(sample);
    cloneSample.Name.ShouldBe("a");
    cloneSample.PrivateValue.ShouldBe(7);
    cloneSample.Numbers.ShouldNotBeSameAs(sample.Numbers);
    cloneSample.Numbers.ShouldBe([1, 2, 3]);
  }

  public void Skip_Ignored_Members_And_Keep_Constructor_Values()
  {
    var sample = new Sample(privateValue: 1) { Ignored = "original", JsonIgnored = "original" };

    Sample? cloneSample = sample.Clone();

    cloneSample.ShouldNotBeNull();

    cloneSample.Id.ShouldNotBe(sample.Id);
    cloneSample.Id.ShouldNotBe(Guid.Empty);
    cloneSample.Ignored.ShouldBe("default");
    cloneSample.JsonIgnored.ShouldBe("default");
  }

  public void Produce_Independent_Nested_Collections()
  {
    var sample = new Sample(privateValue: 0)
    {
      Children = [new Child { Value = 1 }, new Child { Value = 2 }],
      Lookup = new Dictionary<string, Child> { ["x"] = new() { Value = 10 } }
    };

    Sample? cloneSample = sample.Clone();

    cloneSample.ShouldNotBeNull();
    cloneSample.Children[0].Value = 99;
    cloneSample.Lookup["x"].Value = 99;
    cloneSample.Lookup["y"] = new Child { Value = 3 };

    sample.Children[0].Value.ShouldBe(1);
    sample.Lookup["x"].Value.ShouldBe(10);
    sample.Lookup.ContainsKey("y").ShouldBeFalse();
    cloneSample.Lookup["x"].Value.ShouldBe(99);
  }

  public void Preserve_Shared_References_And_Cycles()
  {
    var child = new Child { Value = 5 };
    var sample = new Sample(privateValue: 0) { Children = [child, child] };
    sample.SelfSample = sample;

    Sample? cloneSample = sample.Clone();

    cloneSample.ShouldNotBeNull();

    cloneSample.SelfSample.ShouldBeSameAs(cloneSample);
    cloneSample.Children[0].ShouldBeSameAs(cloneSample.Children[1]);
    cloneSample.Children[0].ShouldNotBeSameAs(child);
  }

  public void Copy_Multi_Dimensional_Arrays()
  {
    ArrayHolder arrayHolder = new()
    {
      Numbers = new[,] { { 1, 2 }, { 3, 4 } },
      Children = new[,] { { new Child { Value = 1 } }, { new Child { Value = 2 } } }
    };

    ArrayHolder? cloneArrayHolder = arrayHolder.Clone();

    cloneArrayHolder.ShouldNotBeNull();

    cloneArrayHolder.Numbers.ShouldNotBeSameAs(arrayHolder.Numbers);
    cloneArrayHolder.Numbers[1, 1].ShouldBe(4);
    cloneArrayHolder.Children[1, 0].ShouldNotBeSameAs(arrayHolder.Children[1, 0]);
    cloneArrayHolder.Children[1, 0].Value.ShouldBe(2);
  }

  public void Deep_Copy_Reference_Fields_Inside_Structs()
  {
    var holder = new Holder { Pair = new Pair { Child = new Child { Value = 1 }, Count = 2 } };

    Holder? cloneHolder = holder.Clone();

    cloneHolder.ShouldNotBeNull();
    cloneHolder.Pair.Child.Value = 50;

    holder.Pair.Child.Value.ShouldBe(1);
    cloneHolder.Pair.Count.ShouldBe(2);
  }

  public void Share_Delegates_And_Types()
  {
    Action action = () => { };
    var sample = new Sample(privateValue: 0) { Callback = action, KindType = typeof(string) };

    Sample? cloneSample = sample.Clone();

    cloneSample.ShouldNotBeNull();

    cloneSample.Callback.ShouldBeSameAs(action);
    cloneSample.KindType.ShouldBeSameAs(typeof(string));
  }

  public void Return_Null_For_Null()
  {
    Sample? sample = null;
    sample.Clone().ShouldBeNull();
  }

  [GenerateClone]
  [NotTest]
  public sealed class Sample
  {
    private readonly int PrivateValueField;

    public Sample() : this(0) { }

    public Sample(int privateValue)
    {
      PrivateValueField = privateValue;
    }

    public int PrivateValue => PrivateValueField;
    public string? Name { get; set; }
    public int[] Numbers { get; set; } = [];
    public List<Child> Children { get; set; } = [];
    public Dictionary<string, Child> Lookup { get; set; } = new();
    public Sample? SelfSample { get; set; }
    public Action? Callback { get; set; }
    public Type? KindType { get; set; }

    [System.Runtime.Serialization.IgnoreDataMember]
    public Guid Id { get; } = Guid.NewGuid();

    [System.Runtime.Serialization.IgnoreDataMember]
    public string Ignored { get; set; } = "default";

    [System.Text.Json.Serialization.JsonIgnore]
    public string JsonIgnored { get; set; } = "default";
  }

  [GenerateClone]
  [NotTest]
  public sealed class Child
  {
    public int Value { get; set; }
  }

  [GenerateClone]
  public struct Pair
  {
    public Child Child;
    public int Count;
  }

  [GenerateClone]
  [NotTest]
  public sealed class Holder
  {
    public Pair Pair;
  }

  [GenerateClone]
  [NotTest]
  public sealed class ArrayHolder
  {
    public int[,] Numbers { get; set; } = new int[0, 0];
    public Child[,] Children { get; set; } = new Child[0, 0];
  }
}
