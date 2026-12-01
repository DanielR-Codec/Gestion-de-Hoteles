using HotelApp.BL.Interfaces;
using HotelApp.Domain.Constants;
using HotelApp.DAL.Exceptions;
using HotelApp.Domain.Exceptions;
using HotelApp.Domain.Entities;
using HotelApp.Web.Models.Employees;
using HotelApp.Web.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelApp.Web.Controllers
{
    public class EmployeesController : AppController
    {
        private readonly IEmployeeService _employees;
        private readonly IHotelService _hotels;
        private readonly IUserService _users;

        public EmployeesController(IEmployeeService employees, IHotelService hotels, IUserService users)
        {
            _employees = employees;
            _hotels = hotels;
            _users = users;
        }

        public async Task<IActionResult> Index(int? hotelId = null, bool includeInactive = false)
        {
            var items = await LoadOrDefaultAsync(() => _employees.GetAllAsync(hotelId, includeInactive), Enumerable.Empty<Employee>());
            var hotels = await LoadOrDefaultAsync(() => _hotels.GetAllAsync(includeInactive: true), Enumerable.Empty<Hotel>());
            var users = await LoadOrDefaultAsync(() => _users.GetAllAsync(), Enumerable.Empty<User>());

            return View(new EmployeeIndexViewModel
            {
                Items = items.ToList(),
                HotelId = hotelId,
                IncludeInactive = includeInactive,
                HotelOptions = HotelOptions(hotels, hotelId),
                HotelNames = hotels.ToDictionary(h => h.HotelId, h => h.Name),
                UserEmails = users.ToDictionary(u => u.UserId, u => u.Email)
            });
        }

        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> Create(int? hotelId = null)
        {
            var model = new EmployeeFormViewModel { HotelId = hotelId ?? 0 };
            await FillOptionsAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> Create(EmployeeFormViewModel model)
        {
            model.EmployeeId = 0;
            if (!ModelState.IsValid)
                return await FormAsync(model);

            try
            {
                await _employees.AddAsync(model.ToEntity(), CurrentUserId);
                ShowSuccess($"Empleado {model.FirstName} {model.LastName} registrado correctamente.");
                return RedirectToAction(nameof(Index));
            }
            catch (HotelAppException ex)
            {
                AddErrors(ex);
                return await FormAsync(model);
            }
        }

        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> Edit(int id)
        {
            var employee = await FindAsync(id);
            if (employee is null)
                return RedirectToAction(nameof(Index));

            return await FormAsync(EmployeeFormViewModel.FromEntity(employee));
        }

        [HttpPost]
        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model)
        {
            model.EmployeeId = id;
            if (!ModelState.IsValid)
                return await FormAsync(model);

            try
            {
                await _employees.UpdateAsync(model.ToEntity(), CurrentUserId);
                ShowSuccess($"Empleado {model.FirstName} {model.LastName} actualizado correctamente.");
                return RedirectToAction(nameof(Index));
            }
            catch (HotelAppException ex)
            {
                AddErrors(ex);
                return await FormAsync(model);
            }
        }

        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> Delete(int id)
        {
            var employee = await FindAsync(id);
            if (employee is null)
                return RedirectToAction(nameof(Index));

            return View("ConfirmDelete", new ConfirmDeleteViewModel
            {
                Id = employee.EmployeeId,
                EntityName = "el empleado",
                Warning = "El empleado quedará inactivo (no se borra de la base de datos).",
                Fields =
                {
                    new("Nombre", $"{employee.FirstName} {employee.LastName}"),
                    new("Cédula", employee.IdentityDocument),
                    new("Cargo", employee.Position)
                }
            });
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = UserRole.Administrator)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _employees.DeleteAsync(id, CurrentUserId);
                ShowSuccess("Empleado desactivado correctamente.");
            }
            catch (HotelAppException ex)
            {
                ShowError(ex.Message);
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> FormAsync(EmployeeFormViewModel model)
        {
            await FillOptionsAsync(model);
            return View("Form", model);
        }

        private async Task FillOptionsAsync(EmployeeFormViewModel model)
        {
            var hotels = await LoadOrDefaultAsync(() => _hotels.GetAllAsync(includeInactive: true), Enumerable.Empty<Hotel>());
            var users = await LoadOrDefaultAsync(() => _users.GetAllAsync(), Enumerable.Empty<User>());

            model.HotelOptions = HotelOptions(hotels.Where(h => h.IsActive || h.HotelId == model.HotelId), model.HotelId);
            model.UserOptions = users
                .Where(u => u.IsActive || u.UserId == model.UserId)
                .OrderBy(u => u.Name)
                .Select(u => new SelectListItem($"{u.Name} ({u.Email})", u.UserId.ToString(), u.UserId == model.UserId))
                .ToList();
        }

        private static IEnumerable<SelectListItem> HotelOptions(IEnumerable<Hotel> hotels, int? selectedId)
        {
            return hotels
                .OrderBy(h => h.Name)
                .Select(h => new SelectListItem(h.Name, h.HotelId.ToString(), h.HotelId == selectedId))
                .ToList();
        }

        private async Task<Employee?> FindAsync(int id)
        {
            try
            {
                var employee = await _employees.GetByIdAsync(id);
                if (employee is null)
                    ShowError("El empleado no existe.");
                return employee;
            }
            catch (HotelAppException ex)
            {
                ShowError(ex.Message);
                return null;
            }
        }
    }
}
