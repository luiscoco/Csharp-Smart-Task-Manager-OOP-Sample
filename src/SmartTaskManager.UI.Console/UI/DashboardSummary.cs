using System;
using System.Collections.Generic;
using System.Linq;
using SmartTaskManager.Application.DTOs;
using SmartTaskManager.Domain.Enums;

namespace SmartTaskManager.UI.Console.UI;

public sealed record DashboardSummary(
    int UserCount,
    int TotalTasks,
    int PendingTasks,
    int CompletedTasks,
    int ArchivedTasks,
    int OverdueTasks)
{
    public static DashboardSummary FromTasks(int userCount, IEnumerable<TaskSummary> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        TaskSummary[] taskArray = tasks.ToArray();

        return new DashboardSummary(
            userCount,
            taskArray.Length,
            taskArray.Count(task => task.Status == TaskStatus.Pending),
            taskArray.Count(task => task.Status == TaskStatus.Completed),
            taskArray.Count(task => task.Status == TaskStatus.Archived),
            taskArray.Count(task => task.IsOverdue));
    }
}
