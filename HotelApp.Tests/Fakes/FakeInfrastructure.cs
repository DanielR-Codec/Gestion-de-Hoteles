using HotelApp.BL.Abstractions;
using HotelApp.BL.Dtos;
using HotelApp.BL.Interfaces;

namespace HotelApp.Tests.Fakes
{
    public class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public List<TransactionIsolation> Transactions { get; } = new();

        public Task<int> SaveChangesAsync()
        {
            SaveCount++;
            return Task.FromResult(1);
        }

        public async Task ExecuteInTransactionAsync(Func<Task> operation, TransactionIsolation isolation = TransactionIsolation.ReadCommitted)
        {
            Transactions.Add(isolation);
            await operation();
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, TransactionIsolation isolation = TransactionIsolation.ReadCommitted)
        {
            Transactions.Add(isolation);
            return await operation();
        }
    }

    public class FakeEmailService : IEmailService
    {
        public List<string> Sent { get; } = new();

        public Task<bool> SendAsync(string to, string subject, string htmlBody)
        {
            Sent.Add(subject);
            return Task.FromResult(true);
        }

        public Task<bool> SendReservationConfirmationAsync(FullReservationDto reservation)
        {
            Sent.Add($"confirmation:{reservation.Reservation.ReservationCode}");
            return Task.FromResult(true);
        }

        public Task<bool> SendReservationCancellationAsync(FullReservationDto reservation, decimal penalty)
        {
            Sent.Add($"cancellation:{reservation.Reservation.ReservationCode}");
            return Task.FromResult(true);
        }
    }

    public class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTime localNow)
        {
            _now = new DateTimeOffset(localNow, TimeSpan.Zero);
        }

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
