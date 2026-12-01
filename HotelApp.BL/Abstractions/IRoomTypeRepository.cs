using System.Threading.Tasks;
using HotelApp.Domain.Entities;

namespace HotelApp.BL.Abstractions
{
    public interface IRoomTypeRepository : IBaseRepository<RoomType>
    {
        /// <summary>true if another room type already uses that name (case-insensitive, whatever the database collation is).</summary>
        Task<bool> NameExistsAsync(string name, int? excludeRoomTypeId = null);
    }
}
