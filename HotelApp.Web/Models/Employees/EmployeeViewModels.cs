using System.ComponentModel.DataAnnotations;
using HotelApp.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelApp.Web.Models.Employees
{
    public class EmployeeIndexViewModel
    {
        public List<Employee> Items { get; set; } = new();
        public int? HotelId { get; set; }
        public bool IncludeInactive { get; set; }
        public IEnumerable<SelectListItem> HotelOptions { get; set; } = Enumerable.Empty<SelectListItem>();
        public IReadOnlyDictionary<int, string> HotelNames { get; set; } = new Dictionary<int, string>();
        public IReadOnlyDictionary<int, string> UserEmails { get; set; } = new Dictionary<int, string>();
    }

    public class EmployeeFormViewModel
    {
        public int EmployeeId { get; set; }

        public bool IsNew => EmployeeId == 0;

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione el hotel.")]
        [Display(Name = "Hotel")]
        public int HotelId { get; set; }

        [Display(Name = "Usuario del sistema (opcional)")]
        public int? UserId { get; set; }

        [Required(ErrorMessage = "La cédula es obligatoria.")]
        [StringLength(30, ErrorMessage = "La cédula no puede pasar de {1} caracteres.")]
        [Display(Name = "Cédula")]
        public string IdentityDocument { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(100, ErrorMessage = "El apellido no puede pasar de {1} caracteres.")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El cargo es obligatorio.")]
        [StringLength(60, ErrorMessage = "El cargo no puede pasar de {1} caracteres.")]
        [Display(Name = "Cargo")]
        public string Position { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(@"^[0-9+()\-\s]{7,20}$", ErrorMessage = "Solo números, espacios y + ( ) - (entre 7 y 20 caracteres).")]
        [Display(Name = "Teléfono")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(150, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [Display(Name = "Correo (opcional)")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "La fecha de ingreso es obligatoria.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de ingreso")]
        public DateTime? HireDate { get; set; } = DateTime.Today;

        [Display(Name = "Activo")]
        public bool IsActive { get; set; } = true;

        public IEnumerable<SelectListItem> HotelOptions { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> UserOptions { get; set; } = Enumerable.Empty<SelectListItem>();

        public static EmployeeFormViewModel FromEntity(Employee employee) => new()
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

        public Employee ToEntity() => new()
        {
            EmployeeId = EmployeeId,
            HotelId = HotelId,
            UserId = UserId,
            IdentityDocument = IdentityDocument,
            FirstName = FirstName,
            LastName = LastName,
            Position = Position,
            Phone = Phone,
            Email = Email!,
            HireDate = HireDate ?? default,
            IsActive = IsActive
        };
    }
}
