using HotelApp.Domain.Constants;
using HotelApp.Domain.Entities;
using HotelApp.Domain.Exceptions;
using HotelApp.Domain.Rules;

namespace HotelApp.Tests.Domain
{
    public class ReservationRulesTests
    {
        private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0);

        [Fact]
        public void ValidateStayDates_rejects_zero_night_stays()
        {
            var ex = Assert.Throws<BusinessRuleException>(() =>
                ReservationRules.ValidateStayDates(new DateTime(2026, 12, 10), new DateTime(2026, 12, 10), Now));

            Assert.Equal("RN-003", ex.Code);
        }

        [Fact]
        public void ValidateStayDates_rejects_arrivals_in_the_past()
        {
            var ex = Assert.Throws<BusinessRuleException>(() =>
                ReservationRules.ValidateStayDates(new DateTime(2026, 11, 30), new DateTime(2026, 12, 2), Now));

            Assert.Equal(ErrorCodes.Validation, ex.Code);
        }

        [Fact]
        public void ValidateStayDates_accepts_a_one_night_stay()
        {
            ReservationRules.ValidateStayDates(new DateTime(2026, 12, 1), new DateTime(2026, 12, 2), Now);
        }

        [Theory]
        [InlineData(2008, 12, 1, true)]
        [InlineData(2008, 12, 2, false)]
        [InlineData(2015, 1, 1, false)]
        public void IsAdult_uses_the_minimum_age(int year, int month, int day, bool expected)
        {
            Assert.Equal(expected, ReservationRules.IsAdult(new DateTime(year, month, day), Now));
        }

        [Fact]
        public void EnsurePrimaryGuestIsAdult_rejects_minors()
        {
            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsurePrimaryGuestIsAdult(new DateTime(2015, 5, 1), Now));

            Assert.Equal("RN-002", ex.Code);
        }

        [Theory]
        [InlineData(0, 1, 0)]
        [InlineData(1, 0, 0)]
        [InlineData(1, 1, -1)]
        [InlineData(1, 1, 101)]
        public void ValidateRequest_rejects_invalid_requests(int guests, int rooms, decimal discount)
        {
            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.ValidateRequest(guests, rooms, discount));

            Assert.Equal(ErrorCodes.Validation, ex.Code);
        }

        [Fact]
        public void EnsureDiscountAllowed_limits_receptionists_to_fifty_percent()
        {
            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureDiscountAllowed(60, UserRole.Receptionist));

            Assert.Equal("RN-012", ex.Code);
            ReservationRules.EnsureDiscountAllowed(50, UserRole.Receptionist);
            ReservationRules.EnsureDiscountAllowed(60, UserRole.Administrator);
        }

        [Fact]
        public void EnsureRoomsCanBeBooked_rejects_rooms_under_maintenance()
        {
            var rooms = new[] { new Room { RoomId = 1, Number = "202", IsActive = true, CurrentStatus = RoomStatus.Maintenance } };

            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureRoomsCanBeBooked(rooms, 1));

            Assert.Equal("RN-011", ex.Code);
        }

        [Fact]
        public void EnsureRoomsCanBeBooked_rejects_missing_or_inactive_rooms()
        {
            var rooms = new[] { new Room { RoomId = 1, Number = "101", IsActive = false, CurrentStatus = RoomStatus.Available } };

            Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureRoomsCanBeBooked(rooms, 1));
            Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureRoomsCanBeBooked(Array.Empty<Room>(), 1));
        }

        [Fact]
        public void EnsureCapacity_rejects_more_guests_than_beds()
        {
            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureCapacity(3, 2));

            Assert.Equal("RN-005", ex.Code);
            ReservationRules.EnsureCapacity(2, 2);
        }

        [Fact]
        public void InitialStatus_depends_on_the_guarantee_payment()
        {
            Assert.Equal(ReservationStatus.Confirmed, ReservationRules.InitialStatus(true));
            Assert.Equal(ReservationStatus.Pending, ReservationRules.InitialStatus(false));
        }

        [Fact]
        public void Prices_and_total_are_computed_from_rates_and_nights()
        {
            var price = ReservationRules.UnitPrice(3800m, 10m);

            Assert.Equal(3420m, price);
            Assert.Equal(2, ReservationRules.Nights(new DateTime(2026, 12, 10), new DateTime(2026, 12, 12)));
            Assert.Equal(6840m + 5000m, ReservationRules.Total(new[] { price, 2500m }, 2));
        }

        [Fact]
        public void CancellationPenalty_charges_the_first_night_only_from_the_arrival_day()
        {
            var prices = new[] { 3800m, 2500m };

            Assert.Equal(0m, ReservationRules.CancellationPenalty(new DateTime(2026, 12, 2), Now, prices));
            Assert.Equal(6300m, ReservationRules.CancellationPenalty(new DateTime(2026, 12, 1), Now, prices));
        }

        [Fact]
        public void EnsureCanCancel_rejects_reservations_already_in_progress()
        {
            var ex = Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureCanCancel(ReservationStatus.InProgress));

            Assert.Equal("CU-007", ex.Code);
            Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureCanCancel(ReservationStatus.Cancelled));
            ReservationRules.EnsureCanCancel(ReservationStatus.Confirmed);
        }

        [Fact]
        public void EnsureCanCheckIn_requires_confirmation_arrival_day_and_check_in_time()
        {
            var arrival = new DateTime(2026, 12, 1);

            Assert.Equal("RN-004", Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureCanCheckIn(ReservationStatus.Pending, arrival, Now)).Code);
            Assert.Equal("RN-006", Assert.Throws<BusinessRuleException>(() => ReservationRules.EnsureCanCheckIn(ReservationStatus.Confirmed, arrival, Now)).Code);
            ReservationRules.EnsureCanCheckIn(ReservationStatus.Confirmed, arrival, arrival.AddHours(15));
        }

        [Fact]
        public void IsLateCheckOut_uses_noon_of_the_departure_day()
        {
            var departure = new DateTime(2026, 12, 12);

            Assert.False(ReservationRules.IsLateCheckOut(departure, departure.AddHours(12)));
            Assert.True(ReservationRules.IsLateCheckOut(departure, departure.AddHours(12).AddMinutes(1)));
        }

        [Fact]
        public void IsNoShow_applies_after_the_cutoff_or_on_later_days()
        {
            var arrival = new DateTime(2026, 12, 1);

            Assert.False(ReservationRules.IsNoShow(arrival, arrival.AddHours(20)));
            Assert.True(ReservationRules.IsNoShow(arrival, arrival.AddHours(23).AddMinutes(59)));
            Assert.True(ReservationRules.IsNoShow(arrival, arrival.AddDays(1)));
        }
    }
}
