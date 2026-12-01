using HotelApp.BL.Abstractions;
using HotelApp.BL.Dtos;
using HotelApp.BL.Services;
using HotelApp.Domain.Constants;
using HotelApp.Domain.Entities;
using HotelApp.Domain.Exceptions;
using HotelApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace HotelApp.Tests.Services
{
    public class ReservationServiceTests
    {
        private const int AdminId = 1;
        private const int ReceptionistId = 2;
        private const int AdultGuestId = 1;
        private const int MinorGuestId = 2;
        private const int SingleRoomId = 1;
        private const int DoubleRoomId = 2;
        private const int MaintenanceRoomId = 3;

        private readonly FakeUserRepository _users = new();
        private readonly FakeGuestRepository _guests = new();
        private readonly FakeRoomTypeRepository _roomTypes = new();
        private readonly FakeReservationDetailRepository _details = new();
        private readonly FakeReservationAuditRepository _audit = new();
        private readonly FakeReservationRepository _reservations;
        private readonly FakeRoomRepository _rooms;
        private readonly FakeUnitOfWork _unitOfWork = new();
        private readonly FakeEmailService _email = new();
        private readonly ReservationService _service;

        public ReservationServiceTests()
        {
            _reservations = new FakeReservationRepository(_details);
            _rooms = new FakeRoomRepository(_reservations);

            _users.Items.Add(new User { UserId = AdminId, Name = "Admin", Email = "admin@hotel.com", Role = UserRole.Administrator, IsActive = true });
            _users.Items.Add(new User { UserId = ReceptionistId, Name = "Recepción", Email = "recepcion@hotel.com", Role = UserRole.Receptionist, IsActive = true });

            _guests.Items.Add(new Guest { GuestId = AdultGuestId, FirstName = "María", LastName = "Pérez", Email = "maria@correo.com", IdentityDocument = "001", BirthDate = new DateTime(1990, 5, 15) });
            _guests.Items.Add(new Guest { GuestId = MinorGuestId, FirstName = "Luis", LastName = "Díaz", Email = "luis@correo.com", IdentityDocument = "002", BirthDate = new DateTime(2012, 1, 1) });

            _roomTypes.Items.Add(new RoomType { RoomTypeId = 1, Name = "Sencilla", MaxCapacity = 1, BaseRate = 2500m });
            _roomTypes.Items.Add(new RoomType { RoomTypeId = 2, Name = "Doble", MaxCapacity = 2, BaseRate = 3800m });

            _rooms.Items.Add(new Room { RoomId = SingleRoomId, Number = "101", FloorId = 1, RoomTypeId = 1, CurrentStatus = RoomStatus.Available, IsActive = true });
            _rooms.Items.Add(new Room { RoomId = DoubleRoomId, Number = "102", FloorId = 1, RoomTypeId = 2, CurrentStatus = RoomStatus.Available, IsActive = true });
            _rooms.Items.Add(new Room { RoomId = MaintenanceRoomId, Number = "202", FloorId = 2, RoomTypeId = 2, CurrentStatus = RoomStatus.Maintenance, IsActive = true });

            _service = new ReservationService(_reservations, _details, _rooms, _roomTypes, _guests, _users, _audit, _email, _unitOfWork,
                new FixedTimeProvider(new DateTime(2026, 12, 1, 10, 0, 0)), NullLogger<ReservationService>.Instance);
        }

        private static CreateReservationRequest Request(int roomId = DoubleRoomId, int guests = 2, int guestId = AdultGuestId, int userId = AdminId, decimal discount = 0, bool guarantee = true) => new()
        {
            GuestId = guestId,
            UserId = userId,
            CheckInDate = new DateTime(2026, 12, 10),
            CheckOutDate = new DateTime(2026, 12, 12),
            GuestCount = guests,
            RoomIds = new List<int> { roomId },
            GuaranteePaymentReceived = guarantee,
            DiscountPercentage = discount
        };

        [Fact]
        public async Task CreateAsync_books_an_available_room_and_computes_the_total()
        {
            var reservation = await _service.CreateAsync(Request());

            Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
            Assert.Equal(7600m, reservation.Total);
            Assert.StartsWith("RES-20261201-", reservation.ReservationCode);
            Assert.Single(_reservations.Items);
            Assert.Equal(DoubleRoomId, Assert.Single(_details.Items).RoomId);
            Assert.Equal(AuditAction.Created, Assert.Single(_audit.Items).Action);
            Assert.Contains(TransactionIsolation.Serializable, _unitOfWork.Transactions);
            Assert.Single(_email.Sent);
        }

        [Fact]
        public async Task CreateAsync_applies_the_discount_and_starts_pending_without_guarantee()
        {
            var reservation = await _service.CreateAsync(Request(discount: 10, guarantee: false));

            Assert.Equal(ReservationStatus.Pending, reservation.Status);
            Assert.Equal(3420m, Assert.Single(_details.Items).UnitPrice);
            Assert.Equal(6840m, reservation.Total);
        }

        [Fact]
        public async Task CreateAsync_rejects_a_room_already_booked_for_those_dates()
        {
            await _service.CreateAsync(Request());

            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(userId: ReceptionistId, guestId: AdultGuestId)));

            Assert.Equal("RN-013", ex.Code);
            Assert.Single(_reservations.Items);
        }

        [Fact]
        public async Task CreateAsync_rejects_another_guest_on_an_occupied_room()
        {
            _guests.Items.Add(new Guest { GuestId = 3, FirstName = "Ana", LastName = "Gómez", Email = "ana@correo.com", IdentityDocument = "003", BirthDate = new DateTime(1985, 1, 1) });
            await _service.CreateAsync(Request());

            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(guestId: 3)));

            Assert.Equal("RN-001", ex.Code);
            Assert.Single(_reservations.Items);
        }

        [Fact]
        public async Task CreateAsync_rejects_more_guests_than_the_room_capacity()
        {
            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(guests: 3)));

            Assert.Equal("RN-005", ex.Code);
            Assert.Empty(_reservations.Items);
        }

        [Fact]
        public async Task CreateAsync_rejects_a_minor_as_primary_guest()
        {
            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(guestId: MinorGuestId)));

            Assert.Equal("RN-002", ex.Code);
            Assert.Empty(_reservations.Items);
        }

        [Fact]
        public async Task CreateAsync_rejects_rooms_under_maintenance()
        {
            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(roomId: MaintenanceRoomId)));

            Assert.Equal("RN-011", ex.Code);
        }

        [Fact]
        public async Task CreateAsync_rejects_a_receptionist_discount_above_the_limit()
        {
            var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Request(userId: ReceptionistId, discount: 60)));

            Assert.Equal("RN-012", ex.Code);
        }

        [Fact]
        public async Task CancelAsync_without_penalty_before_the_arrival_day_frees_the_room()
        {
            var reservation = await _service.CreateAsync(Request());

            var result = await _service.CancelAsync(reservation.ReservationId, AdminId);

            Assert.Equal(0m, result.PenaltyApplied);
            Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
            Assert.True(await _rooms.IsAvailableAsync(DoubleRoomId, new DateTime(2026, 12, 10), new DateTime(2026, 12, 12)));
        }

        [Fact]
        public async Task ConfirmAsync_moves_a_pending_reservation_to_confirmed()
        {
            var reservation = await _service.CreateAsync(Request(guarantee: false));

            await _service.ConfirmAsync(reservation.ReservationId, AdminId);

            Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
            await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ConfirmAsync(reservation.ReservationId, AdminId));
        }
    }
}
