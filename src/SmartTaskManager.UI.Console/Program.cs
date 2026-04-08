using System;
using System.Threading.Tasks;
using SmartTaskManager.Application.Abstractions.Services;
using SmartTaskManager.Application.DTOs;
using SmartTaskManager.Application.Filters;
using SmartTaskManager.Application.Services;
using SmartTaskManager.Domain.Entities;
using SmartTaskManager.Domain.Enums;
using SmartTaskManager.Domain.Interfaces;
using SmartTaskManager.Infrastructure.Notifications;
using SmartTaskManager.Infrastructure.Repositories;
using SmartTaskManager.Infrastructure.Time;
using SmartTaskManager.UI.Console.UI;

namespace SmartTaskManager.UI.Console;

public static class Program
{
    public static async Task Main()
    {
        IDateTimeProvider dateTimeProvider = new SystemDateTimeProvider();
        IRepository<User> userRepository = new UserRepository();
        ITaskRepository taskRepository = new TaskRepository();
        HighPriorityTaskFilter highPriorityTaskFilter = new();
        StatusTaskFilter statusTaskFilter = new();
        OverdueTaskFilter overdueTaskFilter = new();
        UserService userService = new(userRepository);

        TaskService seedingTaskService = CreateTaskService(
            taskRepository,
            userRepository,
            new SilentNotificationService(),
            dateTimeProvider,
            highPriorityTaskFilter,
            statusTaskFilter,
            overdueTaskFilter);

        await SeedSampleDataAsync(userService, seedingTaskService, dateTimeProvider);

        TaskService taskService = CreateTaskService(
            taskRepository,
            userRepository,
            new ConsoleNotificationService(),
            dateTimeProvider,
            highPriorityTaskFilter,
            statusTaskFilter,
            overdueTaskFilter);

        ConsoleRenderer renderer = new();
        Menu menu = new(userService, taskService, renderer);

        await menu.RunAsync();
    }

    private static async Task SeedSampleDataAsync(
        UserService userService,
        TaskService taskService,
        IDateTimeProvider dateTimeProvider)
    {
        User alice = await userService.CreateUserAsync("Alice");
        User bob = await userService.CreateUserAsync("Bob");
        User carla = await userService.CreateUserAsync("Carla");

        await taskService.CreatePersonalTaskAsync(
            alice.Id,
            "Buy groceries",
            "Milk, fruit, and bread.",
            CreateUtcDueDate(dateTimeProvider, 1),
            TaskPriority.Medium,
            "Home");

        await taskService.CreateWorkTaskAsync(
            alice.Id,
            "Prepare sprint review",
            "Finalize demo notes for the team.",
            CreateUtcDueDate(dateTimeProvider, -2),
            TaskPriority.High,
            "Work");

        TaskSummary aliceLinqPractice = await taskService.CreateLearningTaskAsync(
            alice.Id,
            "Complete LINQ exercises",
            "Work through sequence and projection exercises.",
            CreateUtcDueDate(dateTimeProvider, -1),
            TaskPriority.Medium,
            "Study");

        await taskService.CreateWorkTaskAsync(
            bob.Id,
            "Submit expense report",
            "Upload receipts before the finance deadline.",
            CreateUtcDueDate(dateTimeProvider, 0),
            TaskPriority.Critical,
            "Finance");

        TaskSummary bobGymMembership = await taskService.CreatePersonalTaskAsync(
            bob.Id,
            "Renew gym membership",
            "Decide whether to renew for another 3 months.",
            CreateUtcDueDate(dateTimeProvider, -7),
            TaskPriority.Low,
            "Personal Admin");

        await taskService.CreateLearningTaskAsync(
            bob.Id,
            "Watch async/await course",
            "Finish the module on cancellation tokens and task coordination.",
            CreateUtcDueDate(dateTimeProvider, 4),
            TaskPriority.Low,
            "Study");

        await taskService.CreateWorkTaskAsync(
            carla.Id,
            "Prepare portfolio walkthrough",
            "Outline the architecture story for the demo interview.",
            CreateUtcDueDate(dateTimeProvider, 2),
            TaskPriority.High,
            "Portfolio");

        TaskSummary carlaApiTutorial = await taskService.CreateLearningTaskAsync(
            carla.Id,
            "Finish API tutorial",
            "Wrap up the REST API chapter and notes.",
            CreateUtcDueDate(dateTimeProvider, -3),
            TaskPriority.Medium,
            "Study");

        TaskSummary carlaTravelArchive = await taskService.CreatePersonalTaskAsync(
            carla.Id,
            "Archive old travel plan",
            "Keep the notes but remove the task from the active list.",
            CreateUtcDueDate(dateTimeProvider, -10),
            TaskPriority.Low,
            "Travel");

        await taskService.MarkTaskAsCompletedAsync(alice.Id, aliceLinqPractice.Id);
        await taskService.ArchiveTaskAsync(bob.Id, bobGymMembership.Id);
        await taskService.MarkTaskAsCompletedAsync(carla.Id, carlaApiTutorial.Id);
        await taskService.ArchiveTaskAsync(carla.Id, carlaTravelArchive.Id);
    }

    private static DateTime CreateUtcDueDate(IDateTimeProvider dateTimeProvider, int daysOffset)
    {
        DateTime date = dateTimeProvider.UtcNow.Date.AddDays(daysOffset);
        return DateTime.SpecifyKind(date.AddHours(23).AddMinutes(59), DateTimeKind.Utc);
    }

    private static TaskService CreateTaskService(
        ITaskRepository taskRepository,
        IRepository<User> userRepository,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider,
        HighPriorityTaskFilter highPriorityTaskFilter,
        StatusTaskFilter statusTaskFilter,
        OverdueTaskFilter overdueTaskFilter)
    {
        return new TaskService(
            taskRepository,
            userRepository,
            notificationService,
            dateTimeProvider,
            highPriorityTaskFilter,
            statusTaskFilter,
            overdueTaskFilter);
    }
}
