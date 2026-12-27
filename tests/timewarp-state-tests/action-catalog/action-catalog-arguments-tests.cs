#region Purpose
// Record the conversions accepted by generated action executors beyond their advertised schema.
#endregion

#region Design
// Exercise Get directly. Check DateTime.Kind separately because equal clock ticks can hide a
// conversion to local time on a machine whose local time zone is UTC.
#endregion

namespace ActionCatalogArgumentsTests;

public class Should_
{
  public static void Round_Fractional_Arguments_To_The_Nearest_Even_Integer_At_Midpoints()
  {
    (double Input, int Expected)[] cases = [(1.6, 2), (2.5, 2), (3.5, 4), (-1.5, -2)];
    foreach ((double input, int expected) in cases)
    {
      ActionCatalogArguments.Get<int>("SetCount", [input], 0, "count").ShouldBe(expected);
    }
  }

  public static void Accept_Undefined_Enum_Numbers()
  {
    (object Input, DayOfWeek Expected)[] cases = [(7, (DayOfWeek)7), (-1L, (DayOfWeek)(-1)), ("42", (DayOfWeek)42)];
    foreach ((object input, DayOfWeek expectedDayOfWeek) in cases)
    {
      ActionCatalogArguments.Get<DayOfWeek>("SetDay", [input], 0, "day").ShouldBe(expectedDayOfWeek);
    }
  }

  public static void Convert_Utc_Strings_To_Local_DateTimes()
  {
    (string Input, DateTime Utc)[] cases =
    [
      ("2026-01-01T00:15:00Z", new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc)),
      ("2026-07-01T23:45:00Z", new DateTime(2026, 7, 1, 23, 45, 0, DateTimeKind.Utc))
    ];
    foreach ((string input, DateTime utc) in cases)
    {
      DateTime local = ActionCatalogArguments.Get<DateTime>("SetTime", [input], 0, "time");
      local.Kind.ShouldBe(DateTimeKind.Local);
      local.ShouldBe(utc.ToLocalTime());
    }
  }
}
