using System.Security;

namespace TimeSafe.Core;

public static class TaskXml
{
    public const string TaskName = "TimeSafeMensuelle";

    /// <summary>XML du Planificateur de tâches : mensuel, rattrapage si PC éteint (StartWhenAvailable), compte SYSTEM.</summary>
    public static string Monthly(string exePath, int dayOfMonth, int hour)
    {
        dayOfMonth = Math.Clamp(dayOfMonth, 1, 28);
        hour = Math.Clamp(hour, 0, 23);
        var months = string.Join("", new[] { "January","February","March","April","May","June","July","August","September","October","November","December" }
            .Select(m => $"<{m} />"));
        return $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <Triggers>
    <CalendarTrigger>
      <StartBoundary>2026-01-01T{hour:00}:00:00</StartBoundary>
      <Enabled>true</Enabled>
      <ScheduleByMonth><DaysOfMonth><Day>{dayOfMonth}</Day></DaysOfMonth><Months>{months}</Months></ScheduleByMonth>
    </CalendarTrigger>
  </Triggers>
  <Principals><Principal id=""Author""><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <StartWhenAvailable>true</StartWhenAvailable>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Enabled>true</Enabled>
  </Settings>
  <Actions Context=""Author""><Exec><Command>{SecurityElement.Escape(exePath)}</Command><Arguments>--auto</Arguments></Exec></Actions>
</Task>";
    }
}
