using System.Collections.Generic;
using System.Threading.Tasks;
using HotelApp.DAL.Models.dbo;

namespace HotelApp.DAL.Interfaces
{
    public interface IEmployeeRepository : IBaseRepository<Employee>
    {
        Task<IEnumerable<Employee>> GetFilteredAsync(int? hotelId, bool includeInactive);
        Task<bool> IdentityDocumentExistsAsync(string identityDocument, int? excludeEmployeeId = null);
        Task<bool> UserIsLinkedAsync(int userId, int? excludeEmployeeId = null);
    }
}
