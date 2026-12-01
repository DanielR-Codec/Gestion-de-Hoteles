using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HotelApp.Domain.Constants;
using HotelApp.Domain.Exceptions;
using HotelApp.BL.Helpers;
using HotelApp.BL.Interfaces;
using HotelApp.BL.Abstractions;
using HotelApp.Domain.Entities;

namespace HotelApp.BL.Services
{
    public class EmployeeService : IEmployeeService
    {
        private static readonly Regex PhoneFormat = new(@"^[0-9+()\-\s]{7,20}$", RegexOptions.Compiled);

        private readonly IEmployeeRepository _repository;
        private readonly IHotelRepository _hotels;
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;

        public EmployeeService(IEmployeeRepository repository, IHotelRepository hotels, IUserRepository users, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            _repository = repository;
            _hotels = hotels;
            _users = users;
            _unitOfWork = unitOfWork;
            _timeProvider = timeProvider;
        }

        public async Task<IEnumerable<Employee>> GetAllAsync(int? hotelId = null, bool includeInactive = false)
            => await _repository.GetFilteredAsync(hotelId, includeInactive);

        public async Task<Employee?> GetByIdAsync(int id) => await _repository.GetByIdAsync(id);

        public async Task AddAsync(Employee employee, int requestingUserId)
        {
            Validations.NotNull(employee, "el empleado");
            await Permissions.RequireAdministratorAsync(_users, requestingUserId);
            await NormalizeAndValidateAsync(employee, null, null);

            employee.IsActive = true;

            await _repository.AddAsync(employee);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task UpdateAsync(Employee employee, int requestingUserId)
        {
            Validations.NotNull(employee, "el empleado");
            Validations.ValidId(employee.EmployeeId, "el empleado");
            await Permissions.RequireAdministratorAsync(_users, requestingUserId);

            var existing = await _repository.GetByIdAsync(employee.EmployeeId)
                ?? throw new BusinessRuleException(ErrorCodes.NotFound, "El empleado no existe.");

            await NormalizeAndValidateAsync(employee, existing.EmployeeId, existing.HotelId);

            existing.HotelId = employee.HotelId;
            existing.UserId = employee.UserId;
            existing.IdentityDocument = employee.IdentityDocument;
            existing.FirstName = employee.FirstName;
            existing.LastName = employee.LastName;
            existing.Position = employee.Position;
            existing.Phone = employee.Phone;
            existing.Email = employee.Email;
            existing.HireDate = employee.HireDate;
            existing.IsActive = employee.IsActive;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int employeeId, int requestingUserId)
        {
            Validations.ValidId(employeeId, "el empleado");
            await Permissions.RequireAdministratorAsync(_users, requestingUserId);

            var employee = await _repository.GetByIdAsync(employeeId)
                ?? throw new BusinessRuleException(ErrorCodes.NotFound, "El empleado no existe.");

            if (!employee.IsActive)
                throw new BusinessRuleException(ErrorCodes.Validation, $"El empleado {employee.FirstName} {employee.LastName} ya está inactivo.");

            employee.IsActive = false;
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task NormalizeAndValidateAsync(Employee employee, int? existingId, int? currentHotelId)
        {
            employee.IdentityDocument = Validations.MaxLength(Validations.Required(employee.IdentityDocument, "Cédula"), 30, "Cédula");
            employee.FirstName = Validations.MaxLength(Validations.Required(employee.FirstName, "Nombre"), 100, "Nombre");
            employee.LastName = Validations.MaxLength(Validations.Required(employee.LastName, "Apellido"), 100, "Apellido");
            employee.Position = Validations.MaxLength(Validations.Required(employee.Position, "Cargo"), 60, "Cargo");
            employee.Phone = Validations.MaxLength(Validations.Required(employee.Phone, "Teléfono"), 30, "Teléfono");

            if (!PhoneFormat.IsMatch(employee.Phone))
                throw new BusinessRuleException(ErrorCodes.Validation, "El teléfono solo puede tener números, espacios y los símbolos + ( ) - (entre 7 y 20 caracteres).");

            employee.Email = string.IsNullOrWhiteSpace(employee.Email)
                ? null!
                : Validations.MaxLength(Validations.ValidEmail(employee.Email), 150, "Correo");

            if (employee.HireDate == default)
                throw new BusinessRuleException(ErrorCodes.Validation, "La fecha de ingreso es obligatoria.");

            employee.HireDate = employee.HireDate.Date;
            if (employee.HireDate > _timeProvider.GetLocalNow().Date)
                throw new BusinessRuleException(ErrorCodes.Validation, "La fecha de ingreso no puede estar en el futuro.");

            Validations.ValidId(employee.HotelId, "el hotel");
            var hotel = await _hotels.GetByIdAsync(employee.HotelId)
                ?? throw new BusinessRuleException(ErrorCodes.Validation, "El hotel seleccionado no existe.");

            if (!hotel.IsActive && employee.HotelId != currentHotelId)
                throw new BusinessRuleException(ErrorCodes.Validation, $"El hotel '{hotel.Name}' está inactivo y no se le pueden asignar empleados.");

            if (await _repository.IdentityDocumentExistsAsync(employee.IdentityDocument, existingId))
                throw new BusinessRuleException(ErrorCodes.Validation, $"Ya existe un empleado con la cédula {employee.IdentityDocument}.");

            if (employee.UserId is int userId)
            {
                var user = await _users.GetByIdAsync(userId)
                    ?? throw new BusinessRuleException(ErrorCodes.Validation, "El usuario seleccionado no existe.");

                if (await _repository.UserIsLinkedAsync(user.UserId, existingId))
                    throw new BusinessRuleException(ErrorCodes.Validation, $"El usuario {user.Email} ya está asociado a otro empleado.");
            }
        }
    }
}
