using HotelApp.BL.Abstractions;
using HotelApp.Domain.Constants;
using HotelApp.Domain.Entities;

namespace HotelApp.Tests.Fakes
{
    public class FakeUserRepository : InMemoryRepository<User>, IUserRepository
    {
        public FakeUserRepository() : base(u => u.UserId, (u, id) => u.UserId = id) { }

        public Task<User> GetByEmailAsync(string email) => Task.FromResult(Items.FirstOrDefault(u => u.Email == email)!);

        public Task<bool> AnyExistsAsync() => Task.FromResult(Items.Count > 0);
    }

    public class FakeGuestRepository : InMemoryRepository<Guest>, IGuestRepository
    {
        public FakeGuestRepository() : base(g => g.GuestId, (g, id) => g.GuestId = id) { }

        public Task<Guest> GetByDocumentAsync(string document) => Task.FromResult(Items.FirstOrDefault(g => g.IdentityDocument == document)!);

        public Task<IEnumerable<Guest>> SearchAsync(string text) => GetAllAsync();
    }

    public class FakeRoomTypeRepository : InMemoryRepository<RoomType>, IRoomTypeRepository
    {
        public FakeRoomTypeRepository() : base(t => t.RoomTypeId, (t, id) => t.RoomTypeId = id) { }

        public Task<bool> NameExistsAsync(string name, int? excludeRoomTypeId = null)
            => Task.FromResult(Items.Any(t => t.Name == name && t.RoomTypeId != excludeRoomTypeId));
    }

    public class FakeReservationDetailRepository : InMemoryRepository<ReservationDetail>, IReservationDetailRepository
    {
        public FakeReservationDetailRepository() : base(d => d.ReservationDetailId, (d, id) => d.ReservationDetailId = id) { }

        public Task<IEnumerable<ReservationDetail>> GetByReservationAsync(int reservationId)
            => Task.FromResult<IEnumerable<ReservationDetail>>(Items.Where(d => d.ReservationId == reservationId).ToList());

        public Task<IEnumerable<ReservationDetail>> GetByReservationsAsync(IEnumerable<int> reservationIds)
            => Task.FromResult<IEnumerable<ReservationDetail>>(Items.Where(d => reservationIds.Contains(d.ReservationId)).ToList());
    }

    public class FakeReservationAuditRepository : InMemoryRepository<ReservationAudit>, IReservationAuditRepository
    {
        public FakeReservationAuditRepository() : base(a => a.ReservationAuditId, (a, id) => a.ReservationAuditId = id) { }

        public Task<IEnumerable<ReservationAudit>> GetByReservationAsync(int reservationId)
            => Task.FromResult<IEnumerable<ReservationAudit>>(Items.Where(a => a.ReservationId == reservationId).ToList());

        public Task<IEnumerable<ReservationAudit>> GetByRangeAsync(DateTime from, DateTime toExclusive, string? action = null)
            => Task.FromResult<IEnumerable<ReservationAudit>>(Items.Where(a => a.Timestamp >= from && a.Timestamp < toExclusive && (action == null || a.Action == action)).ToList());
    }

    public class FakeReservationRepository : InMemoryRepository<Reservation>, IReservationRepository
    {
        private readonly FakeReservationDetailRepository _details;

        public FakeReservationRepository(FakeReservationDetailRepository details) : base(r => r.ReservationId, (r, id) => r.ReservationId = id)
        {
            _details = details;
        }

        public Task<Reservation> GetByCodeAsync(string code) => Task.FromResult(Items.FirstOrDefault(r => r.ReservationCode == code)!);

        public Task<bool> CodeExistsAsync(string code) => Task.FromResult(Items.Any(r => r.ReservationCode == code));

        public Task<IEnumerable<Reservation>> GetByGuestAsync(int guestId)
            => Task.FromResult<IEnumerable<Reservation>>(Items.Where(r => r.GuestId == guestId).ToList());

        public Task<IEnumerable<Reservation>> GetByDateRangeAsync(DateTime from, DateTime toExclusive)
            => Task.FromResult<IEnumerable<Reservation>>(Items.Where(r => r.CheckInDate < toExclusive && r.CheckOutDate > from).ToList());

        public Task<IEnumerable<Reservation>> GetArrivalsForDateAsync(DateTime date)
            => Task.FromResult<IEnumerable<Reservation>>(Items.Where(r => r.CheckInDate.Date == date.Date && IsUpcoming(r)).ToList());

        public Task<IEnumerable<Reservation>> GetWithoutCheckInUntilAsync(DateTime date)
            => Task.FromResult<IEnumerable<Reservation>>(Items.Where(r => r.CheckInDate.Date <= date.Date && IsUpcoming(r)).ToList());

        public Task<Reservation> GetDuplicateReservationAsync(int guestId, DateTime checkIn, DateTime checkOut, IEnumerable<int> roomIds)
        {
            var match = Items.FirstOrDefault(r => r.GuestId == guestId
                && ReservationStatus.Active.Contains(r.Status)
                && r.CheckInDate < checkOut && r.CheckOutDate > checkIn
                && _details.Items.Any(d => d.ReservationId == r.ReservationId && roomIds.Contains(d.RoomId)));

            return Task.FromResult(match!);
        }

        public bool Overlaps(int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId)
        {
            return Items.Any(r => r.ReservationId != excludeReservationId
                && ReservationStatus.Active.Contains(r.Status)
                && r.CheckInDate < checkOut && r.CheckOutDate > checkIn
                && _details.Items.Any(d => d.ReservationId == r.ReservationId && d.RoomId == roomId));
        }

        private static bool IsUpcoming(Reservation r) => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed;
    }

    public class FakeRoomRepository : InMemoryRepository<Room>, IRoomRepository
    {
        private readonly FakeReservationRepository _reservations;

        public FakeRoomRepository(FakeReservationRepository reservations) : base(r => r.RoomId, (r, id) => r.RoomId = id)
        {
            _reservations = reservations;
        }

        public Task<IEnumerable<Room>> SearchAvailableAsync(DateTime checkIn, DateTime checkOut, int guestCount, int? hotelId = null)
            => Task.FromResult<IEnumerable<Room>>(Items.Where(r => r.IsActive && !_reservations.Overlaps(r.RoomId, checkIn, checkOut, null)).ToList());

        public Task<IEnumerable<Room>> GetFilteredAsync(int? hotelId, int? blockId, int? floorId, bool includeInactive)
            => Task.FromResult<IEnumerable<Room>>(Items.Where(r => includeInactive || r.IsActive).ToList());

        public Task<IEnumerable<Room>> GetByIdsAsync(IEnumerable<int> ids)
            => Task.FromResult<IEnumerable<Room>>(Items.Where(r => ids.Contains(r.RoomId)).ToList());

        public Task<bool> IsAvailableAsync(int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId = null)
            => Task.FromResult(!_reservations.Overlaps(roomId, checkIn, checkOut, excludeReservationId));

        public Task<bool> NumberExistsInHotelAsync(int hotelId, string number, int? excludeRoomId = null)
            => Task.FromResult(Items.Any(r => r.Number == number && r.RoomId != excludeRoomId));

        public Task<bool> AnyRoomsOfTypeAsync(int roomTypeId) => Task.FromResult(Items.Any(r => r.RoomTypeId == roomTypeId));

        public Task<bool> HasUpcomingReservationsAsync(int roomId, DateTime fromDate)
            => Task.FromResult(_reservations.Overlaps(roomId, fromDate, DateTime.MaxValue, null));
    }
}
