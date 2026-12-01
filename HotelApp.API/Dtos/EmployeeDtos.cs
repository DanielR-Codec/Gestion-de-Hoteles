using System.ComponentModel.DataAnnotations;
using HotelApp.Domain.Entities;

namespace HotelApp.API.Dtos
{
    public class EmployeeDto
    {
        public int EmployeeId { get; set; }
        public int HotelId { get; set; }
        public int? UserId { get; set; }
        public string IdentityDocument { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public DateTime HireDate { get; set; }
        public bool IsActive { get; set; }

        public static EmployeeDto FromEntity(Employee employee) => new()
        {
            EmployeeId = employee.EmployeeId,
            HotelId = employee.HotelId,
            UserId = employee.UserId,
            IdentityDocument = employee.IdentityDocument,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Position = employee.Position,
            Phone = employee.Phone,
            Email = employee.Email,
            HireDate = employee.HireDate,
            IsActive = employee.IsActive
        };
    }

    public class EmployeeCreateRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe indicar el hotel del empleado.")]
        public int HotelId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El usuario asociado no es válido.")]
        public int? UserId { get; set; }

        [Required(ErrorMessage = "La cédula es obligatoria.")]
        [StringLength(30, ErrorMessage = "La cédula no puede pasar de {1} caracteres.")]
        public string IdentityDocument { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(100, ErrorMessage = "El apellido no puede pasar de {1} caracteres.")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El cargo es obligatorio.")]
        [StringLength(60, ErrorMessage = "El cargo no puede pasar de {1} caracteres.")]
        public string Position { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(@"^[0-9+()\-\s]{7,20}$", ErrorMessage = "El teléfono solo puede tener números, espacios y los símbolos + ( ) - (entre 7 y 20 caracteres).")]
        public string Phone { get; set; } = string.Empty;

        [StringLength(150, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "La fecha de ingreso es obligatoria.")]
        public DateTime? HireDate { get; set; }

        public Employee ToEntity(int employeeId = 0, bool isActive = true) => new()
        {
            EmployeeId = employeeId,
            HotelId = HotelId,
            UserId = UserId,
            IdentityDocument = IdentityDocument,
            FirstName = FirstName,
            LastName = LastName,
            Position = Position,
            Phone = Phone,
            Email = Email!,
            HireDate = HireDate ?? default,
            IsActive = isActive
        };
    }

    public class EmployeeUpdateRequest : EmployeeCreateRequest
    {
        public bool IsActive { get; set; } = true;
    }
}
