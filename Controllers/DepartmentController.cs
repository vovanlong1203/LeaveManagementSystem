using LeaveManagementSystem.Data;
using LeaveManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class DepartmentController : Controller
{
    private readonly ApplicationDbContext _db;

    public DepartmentController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var departments = await _db.Departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentViewModel { Id = d.Id, Name = d.Name })
            .ToListAsync();
        return View(departments);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new DepartmentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        _db.Departments.Add(new Models.Department
        {
            Name = model.Name,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var department = await _db.Departments.FindAsync(id);
        if (department is null)
            return NotFound();

        return View(new DepartmentViewModel { Id = department.Id, Name = department.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DepartmentViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var department = await _db.Departments.FindAsync(model.Id);
        if (department is null)
            return NotFound();

        department.Name = model.Name;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _db.Departments
            .Include(d => d.Employees)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (department is null)
            return NotFound();

        if (department.Employees.Any())
        {
            TempData["Error"] = "Cannot delete a department that has employees.";
            return RedirectToAction(nameof(Index));
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Department deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
