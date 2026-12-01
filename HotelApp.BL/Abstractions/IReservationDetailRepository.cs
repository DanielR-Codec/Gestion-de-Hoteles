using System.Collections.Generic;
using System.Threading.Tasks;
using HotelApp.Domain.Entities;

namespace HotelApp.BL.Abstractions
{
    public interface IReservationDetailRepository : IBaseRepository<ReservationDetail>
    {
        Task<IEnumerable<ReservationDetail>> GetByReservationAsync(int reservationId);
        Task<IEnumerable<ReservationDetail>> GetByReservationsAsync(IEnumerable<int> reservationIds);
    }
}
