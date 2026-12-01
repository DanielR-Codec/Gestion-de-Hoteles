using HotelApp.BL;
using HotelApp.BL.Dtos;
using HotelApp.BL.Interfaces;
using HotelApp.DAL;
using HotelApp.DAL.Context;
using HotelApp.Domain.Constants;
using HotelApp.Domain.Entities;
using HotelApp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit.Abstractions;

namespace HotelApp.IntegrationTests
{
    public class ReservationFlowTests : IAsyncLifetime
    {
        private const string ConnectionString = "Server=localhost;Database=HotelAppDB_IntegrationTests;Trusted_Connection=True;TrustServerCertificate=True;";

        private readonly ITestOutputHelper _output;
        private ServiceProvider _provider = null!;

        public ReservationFlowTests(ITestOutputHelper output)
        {
            _output = output;
        }

        public async Task InitializeAsync()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<HotelContext>(o => o.UseSqlServer(ConnectionString, b => b.MigrationsAssembly("HotelApp.DAL")));
            services.AddDALDependencies();
            services.AddBLDependencies();
            services.RemoveAll<IEmailService>();
            services.AddScoped<IEmailService, SilentEmailService>();
            _provider = services.BuildServiceProvider();

            using var scope = _provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HotelContext>();
            await context.Database.EnsureDeletedAsync();
            await context.Database.MigrateAsync();

            var applied = await context.Database.GetAppliedMigrationsAsync();
            _output.WriteLine($"Migraciones aplicadas: {string.Join(", ", applied)}");
        }

        public async Task DisposeAsync()
        {
            using (var scope = _provider.CreateScope())
                await scope.ServiceProvider.GetRequiredService<HotelContext>().Database.EnsureDeletedAsync();

            await _provider.DisposeAsync();
        }

        [Fact]
        public async Task Reservation_flow_works_against_sql_server_with_the_current_schema()
        {
            var ids = await SeedAsync();
            var checkIn = DateTime.Today.AddDays(30);

            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IReservationService>();

                var reservation = await service.CreateAsync(new CreateReservationRequest
                {
                    GuestId = ids.GuestId,
                    UserId = ids.UserId,
                    CheckInDate = checkIn,
                    CheckOutDate = checkIn.AddDays(2),
                    GuestCount = 2,
                    RoomIds = new List<int> { ids.RoomId },
                    GuaranteePaymentReceived = true
                });

                _output.WriteLine($"Reserva exitosa: {reservation.ReservationCode} · estado {reservation.Status} · total RD$ {reservation.Total:N2}");
                Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
                Assert.Equal(7600m, reservation.Total);
            }

            using (var scope = _provider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<HotelContext>();
                var saved = await context.Reservations.AsNoTracking().SingleAsync();
                var details = await context.ReservationDetails.AsNoTracking().Where(d => d.ReservationId == saved.ReservationId).ToListAsync();
                var audits = await context.ReservationAudits.AsNoTracking().Where(a => a.ReservationId == saved.ReservationId).ToListAsync();

                _output.WriteLine($"Leída de SQL Server: {saved.ReservationCode}, {details.Count} detalle(s), {audits.Count} auditoría(s)");
                Assert.Equal(3800m, Assert.Single(details).UnitPrice);
                Assert.Equal(AuditAction.Created, Assert.Single(audits).Action);
            }

            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IReservationService>();

                var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateReservationRequest
                {
                    GuestId = ids.OtherGuestId,
                    UserId = ids.UserId,
                    CheckInDate = checkIn.AddDays(1),
                    CheckOutDate = checkIn.AddDays(3),
                    GuestCount = 2,
                    RoomIds = new List<int> { ids.RoomId },
                    GuaranteePaymentReceived = true
                }));

                _output.WriteLine($"Reserva rechazada: {ex.Code} · {ex.Message}");
                Assert.Equal("RN-001", ex.Code);
            }

            using (var scope = _provider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<HotelContext>();
                Assert.Equal(1, await context.Reservations.CountAsync());
            }
        }

        private async Task<(int UserId, int GuestId, int OtherGuestId, int RoomId)> SeedAsync()
        {
            using var scope = _provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HotelContext>();

            var user = new User { Name = "Recepción", Email = "recepcion@prueba.com", PasswordHash = new string('A', 64), Role = UserRole.Receptionist, IsActive = true };
            var guest = new Guest { IdentityDocument = "001-0000001-1", FirstName = "María", LastName = "Pérez", Phone = "809-555-0001", Email = "maria@prueba.com", BirthDate = new DateTime(1990, 5, 15) };
            var otherGuest = new Guest { IdentityDocument = "001-0000002-2", FirstName = "Ana", LastName = "Gómez", Phone = "809-555-0002", Email = "ana@prueba.com", BirthDate = new DateTime(1988, 3, 3) };
            var hotel = new Hotel { Name = "Hotel Integración", Address = "Calle 1", City = "Santo Domingo", Phone = "809-555-0000", IsActive = true };
            var roomType = new RoomType { Name = "Doble", MaxCapacity = 2, BaseRate = 3800m };
            context.AddRange(user, guest, otherGuest, hotel, roomType);
            await context.SaveChangesAsync();

            var block = new Block { HotelId = hotel.HotelId, Name = "Bloque A", IsActive = true };
            context.Add(block);
            await context.SaveChangesAsync();

            var floor = new Floor { BlockId = block.BlockId, Number = 1, IsActive = true };
            context.Add(floor);
            await context.SaveChangesAsync();

            var room = new Room { FloorId = floor.FloorId, RoomTypeId = roomType.RoomTypeId, Number = "101", CurrentStatus = RoomStatus.Available, IsActive = true };
            context.Add(room);
            await context.SaveChangesAsync();

            return (user.UserId, guest.GuestId, otherGuest.GuestId, room.RoomId);
        }

        private sealed class SilentEmailService : IEmailService
        {
            public Task<bool> SendAsync(string to, string subject, string htmlBody) => Task.FromResult(true);

            public Task<bool> SendReservationConfirmationAsync(FullReservationDto reservation) => Task.FromResult(true);

            public Task<bool> SendReservationCancellationAsync(FullReservationDto reservation, decimal penalty) => Task.FromResult(true);
        }
    }
}
