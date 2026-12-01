using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HotelApp.Domain.Entities
{
    public class Employee : IValidatableObject
    {
        [Key]
        public int EmployeeId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El empleado debe pertenecer a un hotel.")]
        public int HotelId { get; set; }

        public int? UserId { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "La cédula del empleado es obligatoria.")]
        [StringLength(30, ErrorMessage = "La cédula no puede pasar de {1} caracteres.")]
        public string IdentityDocument { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "El nombre del empleado es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        public string FirstName { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "El apellido del empleado es obligatorio.")]
        [StringLength(100, ErrorMessage = "El apellido no puede pasar de {1} caracteres.")]
        public string LastName { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "El cargo del empleado es obligatorio.")]
        [StringLength(60, ErrorMessage = "El cargo no puede pasar de {1} caracteres.")]
        public string Position { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "El teléfono del empleado es obligatorio.")]
        [StringLength(30, ErrorMessage = "El teléfono no puede pasar de {1} caracteres.")]
        public string Phone { get; set; }

        [StringLength(150, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [EmailAddress(ErrorMessage = "El correo del empleado no tiene un formato válido.")]
        public string Email { get; set; }

        public DateTime HireDate { get; set; }

        public bool IsActive { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (HireDate == default)
                yield return new ValidationResult("La fecha de ingreso es obligatoria.", new[] { nameof(HireDate) });

            if (UserId is <= 0)
                yield return new ValidationResult("El usuario asociado no es válido.", new[] { nameof(UserId) });
        }
    }
}
