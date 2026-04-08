using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartTaskManager.Domain.Entities;
using SmartTaskManager.Domain.Interfaces;

namespace SmartTaskManager.Infrastructure.Repositories;

public sealed class TaskRepository : InMemoryRepository<BaseTask>, ITaskRepository
{
    public TaskRepository(IEnumerable<BaseTask>? seedData = null)
        : base(seedData)
    {
    }

    public Task<IReadOnlyCollection<BaseTask>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return QueryTasksAsync(
            task => task.UserId == userId,
            cancellationToken);
    }

    public Task<IReadOnlyCollection<BaseTask>> GetByCategoryAsync(
        Guid userId,
        string categoryName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ArgumentException("Category name is required.", nameof(categoryName));
        }

        string normalizedCategoryName = categoryName.Trim();

        return QueryTasksAsync(
            task =>
                task.UserId == userId &&
                string.Equals(task.Category.Name, normalizedCategoryName, StringComparison.OrdinalIgnoreCase),
            cancellationToken);
    }

    private Task<IReadOnlyCollection<BaseTask>> QueryTasksAsync(
        Func<BaseTask, bool> predicate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyCollection<BaseTask> tasks = GetAll()
            .Where(predicate)
            .ToList();

        return Task.FromResult(tasks);
    }
}
