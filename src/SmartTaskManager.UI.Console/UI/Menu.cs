using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SmartTaskManager.Application.DTOs;
using SmartTaskManager.Application.Services;
using SmartTaskManager.Domain.Common;
using SmartTaskManager.Domain.Entities;
using SmartTaskManager.Domain.Enums;
using SmartTaskManager.Domain.Records;
using DomainTaskStatus = SmartTaskManager.Domain.Enums.TaskStatus;

namespace SmartTaskManager.UI.Console.UI;

public sealed class Menu
{
    private static readonly IReadOnlyList<(string Key, string Label, string Description)> DashboardMenuOptions =
    [
        ("1", "View dashboard", "Open the full workspace summary and demo snapshot")
    ];

    private static readonly IReadOnlyList<(string Key, string Label, string Description)> UserMenuOptions =
    [
        ("2", "Create user", "Add a new user account"),
        ("3", "List users", "Review available users"),
        ("4", "Select active user", "Choose who task actions apply to")
    ];

    private static readonly IReadOnlyList<(string Key, string Label, string Description)> TaskMenuOptions =
    [
        ("5", "Create task", "Add a personal, work, or learning task"),
        ("6", "List tasks", "View tasks for the active user"),
        ("7", "Update priority", "Change the priority of an existing task"),
        ("8", "Mark as completed", "Complete a task and keep its history"),
        ("9", "Archive task", "Archive a task without deleting it")
    ];

    private static readonly IReadOnlyList<(string Key, string Label, string Description)> ReviewMenuOptions =
    [
        ("10", "View task history", "See lifecycle events for one task"),
        ("11", "Filter by status", "List tasks with a selected status"),
        ("12", "Filter by priority", "List tasks with a selected priority"),
        ("13", "Show overdue tasks", "Focus on tasks that need attention")
    ];

    private static readonly IReadOnlyList<(string Key, string Label)> TaskTypeOptions =
    [
        ("1", "Personal"),
        ("2", "Work"),
        ("3", "Learning")
    ];

    private static readonly IReadOnlyList<(string Key, string Label)> PriorityOptions =
    [
        ("1", "Low"),
        ("2", "Medium"),
        ("3", "High"),
        ("4", "Critical")
    ];

    private static readonly IReadOnlyList<(string Key, string Label)> StatusOptions =
    [
        ("1", "Pending"),
        ("2", "InProgress"),
        ("3", "Completed"),
        ("4", "Archived")
    ];

    private readonly UserService _userService;
    private readonly TaskService _taskService;
    private readonly ConsoleRenderer _renderer;
    private Guid? _activeUserId;

    public Menu(
        UserService userService,
        TaskService taskService,
        ConsoleRenderer renderer)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public async Task RunAsync()
    {
        bool shouldExit = false;

        while (!shouldExit)
        {
            try
            {
                await RenderHomeAsync();
                string input = ReadInput("Select an option: ");
                shouldExit = await HandleSelectionAsync(input);
            }
            catch (DomainException exception)
            {
                _renderer.RenderError(exception.Message);
                Pause();
            }
            catch (Exception exception)
            {
                _renderer.RenderError($"Unexpected error: {exception.Message}");
                Pause();
            }
        }
    }

    private async Task RenderHomeAsync()
    {
        TryClearConsole();
        _renderer.RenderWelcome();

        IReadOnlyList<User> users = await GetUsersAsync();
        User? activeUser = ResolveActiveUser(users);
        DashboardSummary systemSummary = await BuildDashboardSummaryAsync(users);

        _renderer.RenderSessionSummary(activeUser?.UserName);
        _renderer.RenderDashboardSummary("System Summary", systemSummary);

        if (activeUser is not null)
        {
            DashboardSummary activeUserSummary =
                await BuildDashboardSummaryAsync(new List<User> { activeUser });

            _renderer.RenderDashboardSummary($"Active User Summary ({activeUser.UserName})", activeUserSummary);
        }
        else
        {
            _renderer.RenderHint("Select an active user to make task actions faster.");
        }

        RenderMainMenu();
    }

    private void RenderMainMenu()
    {
        _renderer.RenderMenuSection("Dashboard", DashboardMenuOptions);
        _renderer.RenderMenuSection("User Management", UserMenuOptions);
        _renderer.RenderMenuSection("Task Management", TaskMenuOptions);
        _renderer.RenderMenuSection("Task Review", ReviewMenuOptions);
        _renderer.RenderExitOption();
    }

    private async Task<bool> HandleSelectionAsync(string input)
    {
        switch (input)
        {
            case "1":
                await ViewDashboardAsync();
                return false;
            case "2":
                await CreateUserAsync();
                return false;
            case "3":
                await ListUsersAsync();
                return false;
            case "4":
                await SelectActiveUserAsync();
                return false;
            case "5":
                await CreateTaskAsync();
                return false;
            case "6":
                await ListTasksAsync();
                return false;
            case "7":
                await UpdateTaskPriorityAsync();
                return false;
            case "8":
                await MarkTaskAsCompletedAsync();
                return false;
            case "9":
                await ArchiveTaskAsync();
                return false;
            case "10":
                await ViewTaskHistoryAsync();
                return false;
            case "11":
                await FilterTasksByStatusAsync();
                return false;
            case "12":
                await FilterTasksByPriorityAsync();
                return false;
            case "13":
                await ShowOverdueTasksAsync();
                return false;
            case "0":
                return true;
            default:
                _renderer.RenderWarning("Invalid option. Select one of the numbered menu items.");
                Pause();
                return false;
        }
    }

    private async Task ViewDashboardAsync()
    {
        TryClearConsole();
        _renderer.RenderTitle("Portfolio Dashboard");

        IReadOnlyList<User> users = await GetUsersAsync();
        if (users.Count == 0)
        {
            _renderer.RenderWarning("No users are available yet. Create one to start exploring the app.");
            Pause();
            return;
        }

        User? activeUser = ResolveActiveUser(users);
        IReadOnlyList<TaskSummary> allTasks = await LoadTasksForUsersAsync(users);
        DashboardSummary systemSummary = DashboardSummary.FromTasks(users.Count, allTasks);

        _renderer.RenderDashboardSummary("System Summary", systemSummary);

        if (activeUser is not null)
        {
            IReadOnlyCollection<TaskSummary> activeUserTasks = await _taskService.ListTasksAsync(activeUser.Id);
            DashboardSummary activeUserSummary = DashboardSummary.FromTasks(1, activeUserTasks);

            _renderer.RenderDashboardSummary($"Active User Summary ({activeUser.UserName})", activeUserSummary);
        }
        else
        {
            _renderer.RenderHint("No active user is selected. Use option 4 from the main menu to choose one.");
        }

        IReadOnlyList<TaskSummary> overduePreview = allTasks
            .Where(task => task.IsOverdue)
            .Take(5)
            .ToList();

        if (overduePreview.Count > 0)
        {
            _renderer.RenderTasks(overduePreview, "Overdue Task Preview");
        }
        else
        {
            _renderer.RenderSuccess("No overdue tasks in the current workspace.");
        }

        Pause();
    }

    private async Task CreateUserAsync()
    {
        TryClearConsole();
        _renderer.RenderTitle("User Management / Create User");

        string userName = ReadRequiredText("User name (required): ");
        User user = await _userService.CreateUserAsync(userName);

        _activeUserId = user.Id;

        _renderer.RenderSuccess($"User '{user.UserName}' created and set as the active user.");
        Pause();
    }

    private async Task ListUsersAsync()
    {
        TryClearConsole();

        IReadOnlyList<User> users = await GetUsersAsync();
        _renderer.RenderUsers(users, _activeUserId, "User Management / Users");
        _renderer.RenderHint("The active user is marked as 'Yes' in the Current column.");
        Pause();
    }

    private async Task SelectActiveUserAsync()
    {
        User? user = await SelectUserAsync(
            "User Management / Select Active User",
            "Select a user number to make active (0 to cancel): ",
            rememberSelection: true);

        if (user is null)
        {
            return;
        }

        _renderer.RenderSuccess($"Active user set to '{user.UserName}'.");
        Pause();
    }

    private async Task CreateTaskAsync()
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        TryClearConsole();
        _renderer.RenderTitle("Task Management / Create Task");
        _renderer.RenderSessionSummary(user.UserName);
        _renderer.RenderHint("Leave Category blank to use the default category for the selected task type.");

        TaskInput taskInput = ReadTaskInput();
        TaskSummary task = await CreateTaskForUserAsync(user, taskInput);

        _renderer.RenderTasks(new List<TaskSummary> { task }, "Created Task");
        Pause();
    }

    private async Task ListTasksAsync()
    {
        await ShowTasksForWorkingUserAsync(
            user => _taskService.ListTasksAsync(user.Id),
            user => $"Tasks / {user.UserName}");
    }

    private async Task UpdateTaskPriorityAsync()
    {
        await ExecuteTaskActionAsync(
            "Updated Task",
            async (user, task) =>
            {
                TaskPriority priority = ReadPriority();
                return await _taskService.UpdateTaskPriorityAsync(user.Id, task.Id, priority);
            });
    }

    private async Task MarkTaskAsCompletedAsync()
    {
        await ExecuteTaskActionAsync(
            "Completed Task",
            (user, task) => _taskService.MarkTaskAsCompletedAsync(user.Id, task.Id));
    }

    private async Task ArchiveTaskAsync()
    {
        await ExecuteTaskActionAsync(
            "Archived Task",
            (user, task) => _taskService.ArchiveTaskAsync(user.Id, task.Id));
    }

    private async Task ViewTaskHistoryAsync()
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        TaskSummary? task = await SelectTaskAsync(user, "Task Review / Select Task For History");
        if (task is null)
        {
            return;
        }

        TryClearConsole();

        IReadOnlyCollection<HistoryEntry> history = await _taskService.GetTaskHistoryAsync(user.Id, task.Id);
        _renderer.RenderHistory(history);
        Pause();
    }

    private async Task FilterTasksByStatusAsync()
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        DomainTaskStatus status = ReadStatus();
        await ShowTasksAsync(
            user,
            user => _taskService.FilterTasksByStatusAsync(user.Id, status),
            user => $"Status Filter / {user.UserName} / {status}");
    }

    private async Task FilterTasksByPriorityAsync()
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        TaskPriority priority = ReadPriority();
        await ShowTasksAsync(
            user,
            user => _taskService.FilterTasksByPriorityAsync(user.Id, priority),
            user => $"Priority Filter / {user.UserName} / {priority}");
    }

    private async Task ShowOverdueTasksAsync()
    {
        await ShowTasksForWorkingUserAsync(
            user => _taskService.GetOverdueTasksAsync(user.Id),
            user => $"Overdue Tasks / {user.UserName}");
    }

    private async Task<IReadOnlyList<User>> GetUsersAsync()
    {
        IReadOnlyCollection<User> users = await _userService.ListUsersAsync();
        return users.ToList();
    }

    private User? ResolveActiveUser(IReadOnlyList<User> users)
    {
        if (!_activeUserId.HasValue)
        {
            return null;
        }

        User? activeUser = users.FirstOrDefault(user => user.Id == _activeUserId.Value);
        if (activeUser is null)
        {
            _activeUserId = null;
        }

        return activeUser;
    }

    private async Task<User?> GetWorkingUserAsync()
    {
        IReadOnlyList<User> users = await GetUsersAsync();
        User? activeUser = ResolveActiveUser(users);

        if (activeUser is not null)
        {
            return activeUser;
        }

        return await SelectUserAsync(
            "User Management / Select Active User",
            "Select a user number to continue (0 to cancel): ",
            rememberSelection: true);
    }

    private async Task<User?> SelectUserAsync(
        string title,
        string selectionPrompt,
        bool rememberSelection)
    {
        IReadOnlyList<User> users = await GetUsersAsync();

        TryClearConsole();

        if (users.Count == 0)
        {
            _renderer.RenderTitle(title);
            _renderer.RenderWarning("No users available. Create a user first.");
            Pause();
            return null;
        }

        _renderer.RenderUsers(users, _activeUserId, title);
        int selection = ReadSelection(selectionPrompt, users.Count);
        if (selection == 0)
        {
            return null;
        }

        User selectedUser = users[selection - 1];
        if (rememberSelection)
        {
            _activeUserId = selectedUser.Id;
        }

        return selectedUser;
    }

    private async Task<TaskSummary?> SelectTaskAsync(User user, string title)
    {
        IReadOnlyCollection<TaskSummary> taskCollection = await _taskService.ListTasksAsync(user.Id);
        IReadOnlyList<TaskSummary> tasks = taskCollection.ToList();

        TryClearConsole();

        if (tasks.Count == 0)
        {
            _renderer.RenderTitle(title);
            _renderer.RenderWarning("This user has no tasks.");
            Pause();
            return null;
        }

        _renderer.RenderTasks(tasks, title);
        int selection = ReadSelection("Select a task number (0 to cancel): ", tasks.Count);
        if (selection == 0)
        {
            return null;
        }

        return tasks[selection - 1];
    }

    private async Task ExecuteTaskActionAsync(
        string resultTitle,
        Func<User, TaskSummary, Task<TaskSummary>> action)
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        TaskSummary? task = await SelectTaskAsync(user, $"Task Management / {resultTitle}");
        if (task is null)
        {
            return;
        }

        TaskSummary updatedTask = await action(user, task);

        TryClearConsole();
        _renderer.RenderTasks(new List<TaskSummary> { updatedTask }, resultTitle);
        Pause();
    }

    private async Task ShowTasksForWorkingUserAsync(
        Func<User, Task<IReadOnlyCollection<TaskSummary>>> loadTasks,
        Func<User, string> titleFactory)
    {
        User? user = await GetWorkingUserAsync();
        if (user is null)
        {
            return;
        }

        await ShowTasksAsync(user, loadTasks, titleFactory);
    }

    private async Task ShowTasksAsync(
        User user,
        Func<User, Task<IReadOnlyCollection<TaskSummary>>> loadTasks,
        Func<User, string> titleFactory)
    {
        IReadOnlyList<TaskSummary> tasks = (await loadTasks(user)).ToList();

        TryClearConsole();
        _renderer.RenderTasks(tasks, titleFactory(user));
        Pause();
    }

    private async Task<DashboardSummary> BuildDashboardSummaryAsync(IReadOnlyList<User> users)
    {
        IReadOnlyList<TaskSummary> tasks = await LoadTasksForUsersAsync(users);
        return DashboardSummary.FromTasks(users.Count, tasks);
    }

    private async Task<IReadOnlyList<TaskSummary>> LoadTasksForUsersAsync(IEnumerable<User> users)
    {
        List<TaskSummary> tasks = new();

        foreach (User user in users)
        {
            IReadOnlyCollection<TaskSummary> userTasks = await _taskService.ListTasksAsync(user.Id);
            tasks.AddRange(userTasks);
        }

        return tasks;
    }

    private async Task<TaskSummary> CreateTaskForUserAsync(User user, TaskInput taskInput)
    {
        return taskInput.TaskType switch
        {
            TaskKind.Personal => await _taskService.CreatePersonalTaskAsync(
                user.Id,
                taskInput.Title,
                taskInput.Description,
                taskInput.DueDate,
                taskInput.Priority,
                taskInput.Category),
            TaskKind.Work => await _taskService.CreateWorkTaskAsync(
                user.Id,
                taskInput.Title,
                taskInput.Description,
                taskInput.DueDate,
                taskInput.Priority,
                taskInput.Category),
            _ => await _taskService.CreateLearningTaskAsync(
                user.Id,
                taskInput.Title,
                taskInput.Description,
                taskInput.DueDate,
                taskInput.Priority,
                taskInput.Category)
        };
    }

    private TaskInput ReadTaskInput()
    {
        TaskKind taskType = ReadTaskType();
        string title = ReadRequiredText("Title (required): ");
        string description = ReadOptionalText("Description (optional): ");
        DateTime dueDate = ReadDueDate("Due date (yyyy-MM-dd): ");
        TaskPriority priority = ReadPriority();
        string category = ReadOptionalText("Category (optional): ");

        return new TaskInput(taskType, title, description, dueDate, priority, category);
    }

    private TaskKind ReadTaskType()
    {
        var taskTypeMap = new Dictionary<string, TaskKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["1"] = TaskKind.Personal,
            ["2"] = TaskKind.Work,
            ["3"] = TaskKind.Learning,
            ["personal"] = TaskKind.Personal,
            ["work"] = TaskKind.Work,
            ["learning"] = TaskKind.Learning
        };

        return ReadMappedChoice(
            "Task Type",
            TaskTypeOptions,
            taskTypeMap,
            "Invalid task type. Enter 1-3 or a valid task type name.");
    }

    private TaskPriority ReadPriority()
    {
        return ReadEnumChoice<TaskPriority>(
            "Priority",
            PriorityOptions,
            "Invalid priority. Enter 1-4 or a valid priority name.");
    }

    private DomainTaskStatus ReadStatus()
    {
        return ReadEnumChoice<DomainTaskStatus>(
            "Status",
            StatusOptions,
            "Invalid status. Enter 1-4 or a valid status name.");
    }

    private DateTime ReadDueDate(string prompt)
    {
        while (true)
        {
            string input = ReadInput(prompt);

            if (DateTime.TryParseExact(
                input,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime date))
            {
                return CreateUtcEndOfDay(date);
            }

            if (DateTime.TryParse(input, CultureInfo.CurrentCulture, DateTimeStyles.None, out date))
            {
                return CreateUtcEndOfDay(date);
            }

            _renderer.RenderWarning("Invalid date. Use the yyyy-MM-dd format, for example 2026-04-20.");
        }
    }

    private int ReadSelection(string prompt, int maxValue)
    {
        while (true)
        {
            string input = ReadInput(prompt);

            if (int.TryParse(input, out int value) && value >= 0 && value <= maxValue)
            {
                return value;
            }

            _renderer.RenderWarning($"Invalid selection. Enter a number from 0 to {maxValue}.");
        }
    }

    private string ReadRequiredText(string prompt)
    {
        while (true)
        {
            string input = ReadInput(prompt);
            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            _renderer.RenderWarning("This field is required.");
        }
    }

    private string ReadOptionalText(string prompt)
    {
        string input = ReadInput(prompt);
        return string.IsNullOrWhiteSpace(input) ? string.Empty : input.Trim();
    }

    private string ReadInput(string prompt)
    {
        _renderer.RenderPrompt(prompt);
        return System.Console.ReadLine()?.Trim() ?? string.Empty;
    }

    private void Pause()
    {
        _renderer.RenderPressEnterToContinue();
        System.Console.ReadLine();
    }

    private static void TryClearConsole()
    {
        try
        {
            System.Console.Clear();
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.IO.IOException)
        {
        }
    }

    private static DateTime CreateUtcEndOfDay(DateTime date)
    {
        DateTime normalizedDate = date.Date.AddHours(23).AddMinutes(59);
        return DateTime.SpecifyKind(normalizedDate, DateTimeKind.Utc);
    }

    private TEnum ReadEnumChoice<TEnum>(
        string title,
        IReadOnlyList<(string Key, string Label)> options,
        string validationMessage)
        where TEnum : struct, Enum
    {
        while (true)
        {
            RenderChoiceOptions(title, options);

            string input = ReadInput("Choice: ");

            if (Enum.TryParse<TEnum>(input, out TEnum numericValue) && Enum.IsDefined(numericValue))
            {
                return numericValue;
            }

            if (Enum.TryParse<TEnum>(input, ignoreCase: true, out TEnum namedValue) && Enum.IsDefined(namedValue))
            {
                return namedValue;
            }

            _renderer.RenderWarning(validationMessage);
        }
    }

    private TChoice ReadMappedChoice<TChoice>(
        string title,
        IReadOnlyList<(string Key, string Label)> options,
        IReadOnlyDictionary<string, TChoice> values,
        string validationMessage)
    {
        while (true)
        {
            RenderChoiceOptions(title, options);

            string input = ReadInput("Choice: ");
            if (values.TryGetValue(input, out TChoice? value))
            {
                return value;
            }

            _renderer.RenderWarning(validationMessage);
        }
    }

    private void RenderChoiceOptions(
        string title,
        IReadOnlyList<(string Key, string Label)> options)
    {
        TryClearConsole();
        _renderer.RenderTitle(title);

        foreach ((string key, string label) in options)
        {
            System.Console.WriteLine($"{key}. {label}");
        }
    }

    private enum TaskKind
    {
        Personal,
        Work,
        Learning
    }

    private sealed record TaskInput(
        TaskKind TaskType,
        string Title,
        string Description,
        DateTime DueDate,
        TaskPriority Priority,
        string Category);
}
