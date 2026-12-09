using System;

namespace LegacyTaskApp.Data.Modern.Reporting
{
    public interface ITaskManagerReportingService
    {
        string ExportTasksToCsv(string ownerId);
        double GetCompletionRate(string ownerId);
        int GetOverdueCount(string ownerId);
    }
}
