using LeaveManagementSystem.Data;
using LeaveManagementSystem.Models;
using LeaveManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class EmployeeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public EmployeeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var employees = await _db.Employees
            .Include(e => e.User)
            .Include(e => e.Department)
            .OrderBy(e => e.User.FullName)
            .ToListAsync();

        var model = new List<EmployeeListItemViewModel>();
        foreach (var employee in employees)
        {
            var roles = await _userManager.GetRolesAsync(employee.User);
            model.Add(new EmployeeListItemViewModel
            {
                Id = employee.Id,
                FullName = employee.User.FullName,
                Email = employee.User.Email ?? string.Empty,
                EmployeeCode = employee.EmployeeCode,
                DepartmentName = employee.Department.Name,
                Role = roles.FirstOrDefault() ?? "Employee"
            });
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _db.Employees
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee is null)
            return NotFound();

        var roles = await _userManager.GetRolesAsync(employee.User);
        var currentRole = roles.FirstOrDefault(r => r is "Employee" or "Manager") ?? "Employee";

        return View(new EmployeeViewModel
        {
            Id = employee.Id,
            FullName = employee.User.FullName,
            Email = employee.User.Email ?? string.Empty,
            EmployeeCode = employee.EmployeeCode,
            DepartmentId = employee.DepartmentId,
            Role = currentRole,
            Departments = await GetDepartmentOptionsAsync(),
            AvailableRoles = ["Employee", "Manager"]
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EmployeeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Departments = await GetDepartmentOptionsAsync();
            model.AvailableRoles = ["Employee", "Manager"];
            return View(model);
        }

        var employee = await _db.Employees
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == model.Id);

        if (employee is null)
            return NotFound();

        employee.DepartmentId = model.DepartmentId;
        await _db.SaveChangesAsync();

        var currentRoles = await _userManager.GetRolesAsync(employee.User);
        var rolesToRemove = currentRoles.Where(r => r is "Employee" or "Manager").ToList();
        if (rolesToRemove.Any())
            await _userManager.RemoveFromRolesAsync(employee.User, rolesToRemove);

        await _userManager.AddToRoleAsync(employee.User, model.Role);

        TempData["Success"] = "Employee updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<DepartmentViewModel>> GetDepartmentOptionsAsync()
    {
        return await _db.Departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentViewModel { Id = d.Id, Name = d.Name })
            .ToListAsync();
    }
}
