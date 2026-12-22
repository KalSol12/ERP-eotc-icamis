using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

public sealed class PersonDirectory(IdentityDbContext db) : IPersonDirectory
{
    public Task<bool> PersonExistsAsync(Guid personId, CancellationToken cancellationToken = default) =>
        db.People.AnyAsync(person => person.Id == personId, cancellationToken);
}
