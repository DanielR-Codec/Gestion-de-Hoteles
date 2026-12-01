using HotelApp.API.Dtos;
using HotelApp.BL.Interfaces;
using HotelApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelApp.API.Controllers
{
    [Route("api/employees")]
    public class EmployeesController : ApiControllerBase
    {
        private readonly IEmployeeService _employees;

        public EmployeesController(IEmployeeService employees)
        {
            _employees = employees;
        }

        [HttpGet]
        [ProducesResponseType<IEnumerable<EmployeeDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetAll([FromQuery] int? hotelId = null, [FromQuery] bool includeInactive = false)
        {
            var employees = await _employees.GetAllAsync(hotelId, includeInactive);
            return Ok(employees.Select(EmployeeDto.FromEntity));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EmployeeDto>> GetById(int id)
        {
            var employee = await _employees.GetByIdAsync(id);
            return employee is null ? NotFoundProblem("El empleado no existe.") : Ok(EmployeeDto.FromEntity(employee));
        }

        [HttpPost]
        [Authorize(Roles = UserRole.Administrator)]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<EmployeeDto>> Create(EmployeeCreateRequest request)
        {
            var employee = request.ToEntity();
            await _employees.AddAsync(employee, CurrentUserId);

            return CreatedAtAction(nameof(GetById), new { id = employee.EmployeeId }, EmployeeDto.FromEntity(employee));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = UserRole.Administrator)]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EmployeeDto>> Update(int id, EmployeeUpdateRequest request)
        {
            await _employees.UpdateAsync(request.ToEntity(id, request.IsActive), CurrentUserId);

            var updated = await _employees.GetByIdAsync(id);
            return updated is null ? NotFoundProblem("El empleado no existe.") : Ok(EmployeeDto.FromEntity(updated));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = UserRole.Administrator)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            await _employees.DeleteAsync(id, CurrentUserId);
            return NoContent();
        }
    }
}
