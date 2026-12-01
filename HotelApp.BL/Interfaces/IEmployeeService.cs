using System.Collections.Generic;
using System.Threading.Tasks;
using HotelApp.Domain.Entities;

namespace HotelApp.BL.Interfaces
{
    public interface IEmployeeService
    {
        Task<IEnumerable<Employee>> GetAllAsync(int? hotelId = null, bool includeInactive = false);
        Task<Employee?> GetByIdAsync(int id);
        Task AddAsync(Employee employee, int requestingUserId);
        Task UpdateAsync(Employee employee, int requestingUserId);
        Task DeleteAsync(int employeeId, int requestingUserId);
    }
}
