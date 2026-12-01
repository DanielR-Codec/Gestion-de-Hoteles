using System;
using System.Collections.Generic;
using System.Linq;
using HotelApp.Domain.Constants;
using HotelApp.Domain.Entities;
using HotelApp.Domain.Exceptions;

namespace HotelApp.Domain.Rules
{
    public static class ReservationRules
    {
        public static void ValidateStayDates(DateTime checkIn, DateTime checkOut, DateTime now)
        {
            if (checkIn.Date < now.Date)
                throw new BusinessRuleException(ErrorCodes.Validation, "La fecha de llegada no puede estar en el pasado.");

            if (checkOut.Date < checkIn.Date.AddDays(1))
                throw new BusinessRuleException("RN-003", "La fecha de salida debe ser al menos un día después de la llegada (no existen reservas de 0 noches).");
        }

        public static bool IsAdult(DateTime birthDate, DateTime today)
        {
            var age = today.Year - birthDate.Year;
            if (birthDate.Date > today.Date.AddYears(-age))
                age--;

            return age >= HotelRules.MinPrimaryGuestAge;
        }

        public static int Nights(DateTime checkIn, DateTime checkOut) => (checkOut.Date - checkIn.Date).Days;

        public static void ValidateRequest(int guestCount, int roomCount, decimal discountPercentage)
        {
            if (guestCount < 1)
                throw new BusinessRuleException(ErrorCodes.Validation, "La cantidad de personas debe ser al menos 1.");

            if (roomCount == 0)
                throw new BusinessRuleException(ErrorCodes.Validation, "Debe seleccionar al menos una habitación.");

            if (discountPercentage < 0 || discountPercentage > 100)
                throw new BusinessRuleException(ErrorCodes.Validation, "El descuento debe estar entre 0 y 100%.");
        }

        public static void EnsureDiscountAllowed(decimal discountPercentage, string role)
        {
            if (discountPercentage > HotelRules.MaxReceptionistDiscount && role != UserRole.Administrator)
                throw new BusinessRuleException("RN-012", $"Un recepcionista no puede aplicar un descuento mayor al {HotelRules.MaxReceptionistDiscount:0}% de la tarifa.");
        }

        public static void EnsurePrimaryGuestIsAdult(DateTime birthDate, DateTime now)
        {
            if (!IsAdult(birthDate, now))
                throw new BusinessRuleException("RN-002", "El huésped titular debe ser mayor de edad.");
        }

        public static void EnsureRoomsCanBeBooked(IReadOnlyCollection<Room> rooms, int requestedCount)
        {
            if (rooms.Count != requestedCount || rooms.Any(r => !r.IsActive))
                throw new BusinessRuleException(ErrorCodes.Validation, "Alguna de las habitaciones seleccionadas no existe o está dada de baja.");

            var underMaintenance = rooms.FirstOrDefault(r => r.CurrentStatus == RoomStatus.Maintenance);
            if (underMaintenance is not null)
                throw new BusinessRuleException("RN-011", $"La habitación {underMaintenance.Number} está en Mantenimiento y no se puede reservar.");
        }

        public static void EnsureCapacity(int guestCount, int totalCapacity)
        {
            if (guestCount > totalCapacity)
                throw new BusinessRuleException("RN-005", $"Las habitaciones elegidas admiten {totalCapacity} persona(s) y se pidieron {guestCount}.");
        }

        public static string InitialStatus(bool guaranteePaymentReceived)
            => guaranteePaymentReceived ? ReservationStatus.Confirmed : ReservationStatus.Pending;

        public static decimal UnitPrice(decimal baseRate, decimal discountPercentage)
            => Math.Round(baseRate * (1 - discountPercentage / 100m), 2);

        public static decimal Total(IEnumerable<decimal> unitPrices, int nights) => unitPrices.Sum() * nights;

        public static void EnsureCanConfirm(string status)
        {
            if (status != ReservationStatus.Pending)
                throw new BusinessRuleException(ErrorCodes.Validation, $"Solo se puede confirmar una reserva Pendiente (estado actual: {status}).");
        }

        public static void EnsureDatesCanChange(string status)
        {
            if (status != ReservationStatus.Pending && status != ReservationStatus.Confirmed)
                throw new BusinessRuleException(ErrorCodes.Validation, $"Solo se pueden mover las fechas de reservas Pendientes o Confirmadas (estado actual: {status}).");
        }

        public static void EnsureRoomNotUnderMaintenance(Room room)
        {
            if (room.CurrentStatus == RoomStatus.Maintenance)
                throw new BusinessRuleException("RN-011", $"La habitación {room.Number} está en Mantenimiento.");
        }

        public static void EnsureCanCancel(string status)
        {
            if (status == ReservationStatus.InProgress)
                throw new BusinessRuleException("CU-007", "El huésped ya hizo Check-in: no se puede cancelar, hay que hacerle el Check-out normal.");

            if (status != ReservationStatus.Pending && status != ReservationStatus.Confirmed)
                throw new BusinessRuleException(ErrorCodes.Validation, $"La reserva está '{status}' y no se puede cancelar.");
        }

        public static decimal CancellationPenalty(DateTime checkInDate, DateTime now, IEnumerable<decimal> unitPrices)
            => now.Date >= checkInDate.Date ? unitPrices.Sum() : 0m;

        public static void EnsureCanCheckIn(string status, DateTime checkInDate, DateTime now)
        {
            if (status == ReservationStatus.Pending)
                throw new BusinessRuleException("RN-004", "La reserva está Pendiente: falta confirmar el pago de garantía antes del Check-in.");

            if (status != ReservationStatus.Confirmed)
                throw new BusinessRuleException(ErrorCodes.Validation, $"Solo se puede hacer Check-in a reservas Confirmadas (estado actual: {status}).");

            if (checkInDate.Date != now.Date)
                throw new BusinessRuleException(ErrorCodes.Validation, $"Hoy no es la fecha de llegada de esta reserva (llegada: {checkInDate:dd/MM/yyyy}).");

            if (now.TimeOfDay < HotelRules.CheckInTime)
                throw new BusinessRuleException("RN-006", $"El Check-in oficial es a partir de las {HotelRules.CheckInTime:hh\\:mm}.");
        }

        public static void EnsureRoomReadyForCheckIn(Room room)
        {
            if (room.CurrentStatus != RoomStatus.Available)
                throw new BusinessRuleException("CU-008", $"La habitación {room.Number} todavía está '{room.CurrentStatus}'. Pídale al huésped que espere.");
        }

        public static void EnsureCanCheckOut(string status)
        {
            if (status != ReservationStatus.InProgress)
                throw new BusinessRuleException(ErrorCodes.Validation, $"Solo se puede hacer Check-out a reservas En Curso (estado actual: {status}).");
        }

        public static bool IsLateCheckOut(DateTime checkOutDate, DateTime now) => now > checkOutDate.Date + HotelRules.CheckOutTime;

        public static bool IsNoShow(DateTime checkInDate, DateTime now)
            => checkInDate.Date < now.Date || now.TimeOfDay >= HotelRules.NoShowCutoffTime;
    }
}
