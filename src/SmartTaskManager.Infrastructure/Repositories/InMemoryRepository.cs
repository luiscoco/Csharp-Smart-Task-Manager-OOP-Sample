using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartTaskManager.Domain.Common;
using SmartTaskManager.Domain.Interfaces;

namespace SmartTaskManager.Infrastructure.Repositories;

public class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly List<T> _entities;
    private readonly object _syncRoot = new();

    public InMemoryRepository(IEnumerable<T>? seedData = null)
    {
        _entities = seedData?.ToList() ?? new List<T>();
    }

    public void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        ExecuteLocked(() =>
        {
            bool alreadyExists = _entities.Any(existingEntity => existingEntity.Id == entity.Id);
            if (alreadyExists)
            {
                throw new DomainException($"An entity with id '{entity.Id}' already exists.");
            }

            _entities.Add(entity);
        });
    }

    public IReadOnlyCollection<T> GetAll()
    {
        return ExecuteLocked(() => _entities.ToList());
    }

    public T? GetById(Guid id)
    {
        return id == Guid.Empty
            ? default
            : ExecuteLocked(() => _entities.FirstOrDefault(entity => entity.Id == id));
    }

    public void Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        ExecuteLocked(() =>
        {
            int index = _entities.FindIndex(existingEntity => existingEntity.Id == entity.Id);
            if (index < 0)
            {
                throw new DomainException($"Entity with id '{entity.Id}' was not found.");
            }

            _entities[index] = entity;
        });
    }

    public void Remove(Guid id)
    {
        EnsureIdentifierProvided(id);

        ExecuteLocked(() =>
        {
            T? entity = _entities.FirstOrDefault(existingEntity => existingEntity.Id == id);
            if (entity is null)
            {
                throw new DomainException($"Entity with id '{id}' was not found.");
            }

            _entities.Remove(entity);
        });
    }

    public virtual Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetById(id));
    }

    public virtual Task<IReadOnlyCollection<T>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetAll());
    }

    public virtual Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Add(entity);
        return Task.CompletedTask;
    }

    public virtual Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Update(entity);
        return Task.CompletedTask;
    }

    public virtual Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Remove(id);
        return Task.CompletedTask;
    }

    private static void EnsureIdentifierProvided(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("A valid identifier is required.");
        }
    }

    private void ExecuteLocked(Action action)
    {
        lock (_syncRoot)
        {
            action();
        }
    }

    private TResult ExecuteLocked<TResult>(Func<TResult> action)
    {
        lock (_syncRoot)
        {
            return action();
        }
    }
}
