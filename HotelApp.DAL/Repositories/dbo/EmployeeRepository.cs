using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HotelApp.DAL.Base;
using HotelApp.DAL.Context;
using HotelApp.BL.Abstractions;
using HotelApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelApp.DAL.Repositories.dbo
{
    public class EmployeeRepository : BaseRepository<Employee>, IEmployeeRepository
    {
        public EmployeeRepository(HotelContext context, ILogger<EmployeeRepository> logger) : base(context, logger) { }

        public Task<IEnumerable<Employee>> GetFilteredAsync(int? hotelId, bool includeInactive)
        {
            return ExecuteAsync<IEnumerable<Employee>>(async () =>
                await _dbSet.Where(e => (includeInactive || e.IsActive)
                                     && (hotelId == null || e.HotelId == hotelId))
                            .OrderBy(e => e.LastName)
                            .ThenBy(e => e.FirstName)
                            .ToListAsync(),
                nameof(GetFilteredAsync));
        }

        public Task<bool> IdentityDocumentExistsAsync(string identityDocument, int? excludeEmployeeId = null)
        {
            if (string.IsNullOrWhiteSpace(identityDocument))
                return Task.FromResult(false);

            var clean = identityDocument.Trim();
            return ExecuteAsync(async () =>
                await _dbSet.AnyAsync(e => e.IdentityDocument == clean
                                        && (excludeEmployeeId == null || e.EmployeeId != excludeEmployeeId)),
                nameof(IdentityDocumentExistsAsync));
        }

        public Task<bool> UserIsLinkedAsync(int userId, int? excludeEmployeeId = null)
        {
            if (userId <= 0)
                return Task.FromResult(false);

            return ExecuteAsync(async () =>
                await _dbSet.AnyAsync(e => e.UserId == userId
                                        && (excludeEmployeeId == null || e.EmployeeId != excludeEmployeeId)),
                nameof(UserIsLinkedAsync));
        }
    }
}
