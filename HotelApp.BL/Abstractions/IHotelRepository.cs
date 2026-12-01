using System.Collections.Generic;
using System.Threading.Tasks;
using HotelApp.Domain.Entities;

namespace HotelApp.BL.Abstractions
{
    public interface IHotelRepository : IBaseRepository<Hotel>
    {
        Task<IEnumerable<Hotel>> GetFilteredAsync(bool includeInactive);
        Task<bool> NameExistsAsync(string name, int? excludeHotelId = null);
        Task<bool> HasActiveBlocksAsync(int hotelId);
    }
}
