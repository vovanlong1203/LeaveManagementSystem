using LeaveManagementSystem.Data;
using LeaveManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class LeaveTypeController : Controller
{
    private readonly ApplicationDbContext _db;

    public LeaveTypeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var leaveTypes = await _db.LeaveTypes
            .OrderBy(lt => lt.Name)
            .Select(lt => new LeaveTypeViewModel
            {
                Id = lt.Id,
                Name = lt.Name,
                DaysPerYear = lt.DaysPerYear
            })
            .ToListAsync();
        return View(leaveTypes);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new LeaveTypeViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveTypeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        _db.LeaveTypes.Add(new Models.LeaveType
        {
            Name = model.Name,
            DaysPerYear = model.DaysPerYear
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Leave type created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var leaveType = await _db.LeaveTypes.FindAsync(id);
        if (leaveType is null)
            return NotFound();

        return View(new LeaveTypeViewModel
        {
            Id = leaveType.Id,
            Name = leaveType.Name,
            DaysPerYear = leaveType.DaysPerYear
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(LeaveTypeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var leaveType = await _db.LeaveTypes.FindAsync(model.Id);
        if (leaveType is null)
            return NotFound();

        leaveType.Name = model.Name;
        leaveType.DaysPerYear = model.DaysPerYear;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Leave type updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var leaveType = await _db.LeaveTypes
            .Include(lt => lt.LeaveRequests)
            .FirstOrDefaultAsync(lt => lt.Id == id);

        if (leaveType is null)
            return NotFound();

        if (leaveType.LeaveRequests.Any())
        {
            TempData["Error"] = "Cannot delete a leave type that is used in requests.";
            return RedirectToAction(nameof(Index));
        }

        _db.LeaveTypes.Remove(leaveType);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Leave type deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
