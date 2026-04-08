using System;
using System.Collections.Generic;
using System.Linq;
using SmartTaskManager.Application.DTOs;
using SmartTaskManager.Domain.Entities;
using SmartTaskManager.Domain.Enums;
using SmartTaskManager.Domain.Records;

namespace SmartTaskManager.UI.Console.UI;

public sealed class ConsoleRenderer
{
    private const int MenuLabelWidth = 28;
    private const int UserNameWidth = 22;
    private const int UserIdWidth = 8;
    private const int UserCurrentWidth = 10;
    private const int TaskTitleWidth = 28;
    private const int TaskPriorityWidth = 10;
    private const int TaskStatusWidth = 12;
    private const int TaskDueDateWidth = 10;
    private const int TaskTypeWidth = 10;
    private const int TaskCategoryWidth = 14;
    private const int TaskAlertWidth = 10;
    private const int TaskTableWidth = 106;

    public void RenderWelcome()
    {
        RenderTitle("Smart Task Manager");
        RenderMessage("A layered .NET console app for users, tasks, and task lifecycles.");
    }

    public void RenderSessionSummary(string? activeUserName)
    {
        RenderSectionTitle("Workspace");
        RenderKeyValue("Active user", activeUserName ?? "Not selected");
    }

    public void RenderDashboardSummary(string title, DashboardSummary summary)
    {
        RenderSectionTitle(title);
        RenderKeyValue("Users", summary.UserCount.ToString());
        RenderKeyValue("Total tasks", summary.TotalTasks.ToString());
        RenderKeyValue("Pending", summary.PendingTasks.ToString());
        RenderKeyValue("Completed", summary.CompletedTasks.ToString(), ConsoleColor.Green);
        RenderKeyValue("Archived", summary.ArchivedTasks.ToString(), ConsoleColor.DarkGray);
        RenderKeyValue(
            "Overdue",
            summary.OverdueTasks.ToString(),
            summary.OverdueTasks > 0 ? ConsoleColor.Yellow : null);
    }

    public void RenderMenuSection(
        string title,
        IReadOnlyList<(string Key, string Label, string Description)> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        RenderSectionTitle(title);

        foreach ((string key, string label, string description) in options)
        {
            System.Console.WriteLine(
                $" {key.PadLeft(2)}. {FormatCell(label, MenuLabelWidth)} {description}");
        }
    }

    public void RenderExitOption()
    {
        RenderSectionTitle("Exit");
        System.Console.WriteLine("  0. Exit application");
        System.Console.WriteLine();
    }

    public void RenderUsers(
        IReadOnlyList<User> users,
        Guid? activeUserId = null,
        string title = "Users")
    {
        RenderTitle(title);

        if (users.Count == 0)
        {
            RenderMessage("No users found.");
            return;
        }

        WriteUserTableHeader();

        for (int index = 0; index < users.Count; index++)
        {
            User user = users[index];
            bool isActiveUser = activeUserId.HasValue && user.Id == activeUserId.Value;

            WriteUserRow(index + 1, user, isActiveUser);
        }
    }

    public void RenderTasks(IReadOnlyList<TaskSummary> tasks, string title)
    {
        RenderTitle(title);

        if (tasks.Count == 0)
        {
            RenderMessage("No tasks found.");
            return;
        }

        WriteTaskTableHeader();

        for (int index = 0; index < tasks.Count; index++)
        {
            TaskSummary task = tasks[index];
            WriteTaskRow(index + 1, task);
            WriteTaskDetails(task);
            System.Console.WriteLine(new string('-', TaskTableWidth));
        }
    }

    public void RenderHistory(IReadOnlyCollection<HistoryEntry> historyEntries)
    {
        RenderTitle("Task History");

        if (historyEntries.Count == 0)
        {
            RenderMessage("No history entries found.");
            return;
        }

        int index = 1;
        foreach (HistoryEntry entry in historyEntries.OrderBy(item => item.OccurredOnUtc))
        {
            System.Console.WriteLine($"[{index}] {entry.OccurredOnUtc:yyyy-MM-dd HH:mm:ss} UTC");
            System.Console.WriteLine($"    Action : {entry.Action}");
            System.Console.WriteLine($"    Details: {entry.Details}");
            System.Console.WriteLine(new string('-', 50));
            index++;
        }
    }

    public void RenderTitle(string title)
    {
        System.Console.WriteLine();
        WriteColoredLine(new string('=', title.Length), ConsoleColor.Cyan);
        WriteColoredLine(title, ConsoleColor.Cyan);
        WriteColoredLine(new string('=', title.Length), ConsoleColor.Cyan);
    }

    public void RenderSectionTitle(string title)
    {
        System.Console.WriteLine();
        WriteColoredLine(title, ConsoleColor.DarkCyan);
        System.Console.WriteLine(new string('-', title.Length));
    }

    public void RenderMessage(string message)
    {
        WriteLineIfNotEmpty(message);
    }

    public void RenderHint(string message)
    {
        WriteLineWithPrefix("Tip", message, ConsoleColor.DarkCyan);
    }

    public void RenderWarning(string message)
    {
        WriteLineWithPrefix("Warning", message, ConsoleColor.Yellow);
    }

    public void RenderError(string message)
    {
        WriteLineWithPrefix("Error", message, ConsoleColor.Red);
    }

    public void RenderSuccess(string message)
    {
        WriteLineWithPrefix("Success", message, ConsoleColor.Green);
    }

    public void RenderPrompt(string prompt)
    {
        WriteColored(prompt, ConsoleColor.Cyan);
    }

    public void RenderPressEnterToContinue()
    {
        System.Console.WriteLine();
        WriteColored("Press Enter to continue...", ConsoleColor.DarkGray);
    }

    private static void WriteUserTableHeader()
    {
        System.Console.WriteLine();
        System.Console.WriteLine(
            $" # | {FormatCell("Name", UserNameWidth)} | {FormatCell("Id", UserIdWidth)} | " +
            $"{FormatCell("Current", UserCurrentWidth)}");
        System.Console.WriteLine(new string('-', 52));
    }

    private static void WriteUserRow(int rowNumber, User user, bool isActiveUser)
    {
        string row = $"{rowNumber.ToString().PadLeft(2)} | " +
                     $"{FormatCell(user.UserName, UserNameWidth)} | " +
                     $"{FormatCell(FormatId(user.Id), UserIdWidth)} | " +
                     $"{FormatCell(isActiveUser ? "Yes" : "-", UserCurrentWidth)}";

        WriteColoredLine(row, isActiveUser ? ConsoleColor.Cyan : null);
    }

    private static void WriteTaskTableHeader()
    {
        System.Console.WriteLine();
        System.Console.WriteLine(
            $" # | {FormatCell("Title", TaskTitleWidth)} | {FormatCell("Priority", TaskPriorityWidth)} | " +
            $"{FormatCell("Status", TaskStatusWidth)} | {FormatCell("Due Date", TaskDueDateWidth)} | " +
            $"{FormatCell("Type", TaskTypeWidth)} | {FormatCell("Category", TaskCategoryWidth)} | " +
            $"{FormatCell("Alert", TaskAlertWidth)}");
        System.Console.WriteLine(new string('-', TaskTableWidth));
    }

    private static void WriteTaskRow(int rowNumber, TaskSummary task)
    {
        string row = $"{rowNumber.ToString().PadLeft(2)} | " +
                     $"{FormatCell(task.Title, TaskTitleWidth)} | " +
                     $"{FormatCell(task.Priority.ToString(), TaskPriorityWidth)} | " +
                     $"{FormatCell(task.Status.ToString(), TaskStatusWidth)} | " +
                     $"{FormatCell(task.DueDate.ToString("yyyy-MM-dd"), TaskDueDateWidth)} | " +
                     $"{FormatCell(task.TaskType, TaskTypeWidth)} | " +
                     $"{FormatCell(task.CategoryName, TaskCategoryWidth)} | " +
                     $"{FormatCell(GetTaskAlert(task), TaskAlertWidth)}";

        WriteColoredLine(row, GetTaskRowColor(task));
    }

    private static void WriteTaskDetails(TaskSummary task)
    {
        System.Console.WriteLine($"     Description : {FormatText(task.Description)}");
        System.Console.WriteLine($"     Task Id     : {FormatId(task.Id)}");
        System.Console.WriteLine($"     History     : {task.HistoryCount} entries");
    }

    private void RenderKeyValue(string label, string value, ConsoleColor? valueColor = null)
    {
        string text = $"{label.PadRight(12)}: {value}";
        WriteColoredLine(text, valueColor);
    }

    private static string GetTaskAlert(TaskSummary task)
    {
        return task.IsOverdue ? "OVERDUE" : "-";
    }

    private static ConsoleColor? GetTaskRowColor(TaskSummary task)
    {
        if (task.IsOverdue)
        {
            return ConsoleColor.Yellow;
        }

        return task.Status switch
        {
            TaskStatus.Completed => ConsoleColor.Green,
            TaskStatus.Archived => ConsoleColor.DarkGray,
            _ => null
        };
    }

    private static void WriteLineWithPrefix(string prefix, string message, ConsoleColor? color = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        WriteColoredLine($"{prefix}: {message}", color);
    }

    private static void WriteLineIfNotEmpty(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            System.Console.WriteLine(message);
        }
    }

    private static string FormatId(Guid id)
    {
        string fullId = id.ToString("N");
        return fullId[..8];
    }

    private static string FormatCell(string value, int width)
    {
        string normalized = FormatText(value);
        if (normalized.Length > width)
        {
            return normalized[..(width - 3)] + "...";
        }

        return normalized.PadRight(width);
    }

    private static string FormatText(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
    }

    private static void WriteColored(string text, ConsoleColor? color)
    {
        if (color is null || System.Console.IsOutputRedirected)
        {
            System.Console.Write(text);
            return;
        }

        ConsoleColor originalColor = System.Console.ForegroundColor;
        System.Console.ForegroundColor = color.Value;
        System.Console.Write(text);
        System.Console.ForegroundColor = originalColor;
    }

    private static void WriteColoredLine(string text, ConsoleColor? color)
    {
        if (color is null || System.Console.IsOutputRedirected)
        {
            System.Console.WriteLine(text);
            return;
        }

        ConsoleColor originalColor = System.Console.ForegroundColor;
        System.Console.ForegroundColor = color.Value;
        System.Console.WriteLine(text);
        System.Console.ForegroundColor = originalColor;
    }
}
