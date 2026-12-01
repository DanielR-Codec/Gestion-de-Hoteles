using HotelApp.BL.Interfaces;
using HotelApp.BL.Abstractions;
using HotelApp.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HotelApp.BL.Services
{
    public class ReservationDetailService : IReservationDetailService
    {
        private readonly IReservationDetailRepository _repository;

        public ReservationDetailService(IReservationDetailRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ReservationDetail>> GetAllAsync() => await _repository.GetAllAsync();
        public async Task<ReservationDetail?> GetByIdAsync(int id) => await _repository.GetByIdAsync(id);
        public async Task<IEnumerable<ReservationDetail>> GetByReservationAsync(int reservationId) => await _repository.GetByReservationAsync(reservationId);
    }
}
