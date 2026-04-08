using System.Collections.Generic;
using SmartTaskManager.Domain.Entities;

namespace SmartTaskManager.Infrastructure.Repositories;

public sealed class UserRepository : InMemoryRepository<User>
{
    public UserRepository(IEnumerable<User>? seedData = null)
        : base(seedData)
    {
    }
}
