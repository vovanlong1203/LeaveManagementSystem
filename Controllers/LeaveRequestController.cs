using LeaveManagementSystem.Data;
using LeaveManagementSystem.Helpers;
using LeaveManagementSystem.Models;
using LeaveManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Controllers;

[Authorize(Roles = "Employee,Manager,Admin")]
public class LeaveRequestController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public LeaveRequestController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var employee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
        if (employee is null && !User.IsInRole("Admin"))
        {
            TempData["Error"] = "Employee profile not found.";
            return RedirectToAction("Index", "Dashboard");
        }

        IQueryable<LeaveRequest> query = _db.LeaveRequests
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Employee).ThenInclude(e => e.User);

        if (!User.IsInRole("Admin"))
        {
            query = query.Where(lr => lr.EmployeeId == employee!.Id);
        }

        var requests = await query
            .OrderByDescending(lr => lr.CreatedAt)
            .Select(lr => new LeaveRequestListItemViewModel
            {
                Id = lr.Id,
                LeaveTypeName = lr.LeaveType.Name,
                StartDate = lr.StartDate,
                EndDate = lr.EndDate,
                TotalDays = lr.TotalDays,
                Status = lr.Status,
                CreatedAt = lr.CreatedAt,
                EmployeeName = lr.Employee.User.FullName
            })
            .ToListAsync();

        return View(requests);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var employee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
        if (employee is null)
        {
            TempData["Error"] = "Only employees can create leave requests.";
            return RedirectToAction(nameof(Index));
        }

        return View(await BuildLeaveRequestViewModelAsync(new LeaveRequestViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveRequestViewModel model)
    {
        var employee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
        if (employee is null)
        {
            TempData["Error"] = "Only employees can create leave requests.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
            return View(await BuildLeaveRequestViewModelAsync(model));

        if (model.EndDate < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "End date must be on or after start date.");
            return View(await BuildLeaveRequestViewModelAsync(model));
        }

        var totalDays = CurrentUserHelper.CalculateTotalDays(model.StartDate, model.EndDate);
        if (await HasOverlappingRequestAsync(employee.Id, model.StartDate, model.EndDate))
        {
            ModelState.AddModelError(string.Empty, "You already have a pending or approved request in this date range.");
            return View(await BuildLeaveRequestViewModelAsync(model));
        }

        _db.LeaveRequests.Add(new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveTypeId = model.LeaveTypeId,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            TotalDays = totalDays,
            Reason = model.Reason,
            Status = LeaveRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Leave request submitted successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var request = await _db.LeaveRequests
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Employee).ThenInclude(e => e.User)
            .Include(lr => lr.Employee).ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(lr => lr.Id == id);

        if (request is null)
            return NotFound();

        if (!await CanAccessRequestAsync(request))
            return Forbid();

        return View(request);
    }

    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> Pending()
    {
        var query = _db.LeaveRequests
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Employee).ThenInclude(e => e.User)
            .Include(lr => lr.Employee).ThenInclude(e => e.Department)
            .Where(lr => lr.Status == LeaveRequestStatus.Pending);

        if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
        {
            var managerEmployee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
            if (managerEmployee is null)
                return RedirectToAction("Index", "Dashboard");

            query = query.Where(lr => lr.Employee.DepartmentId == managerEmployee.DepartmentId);
        }

        var requests = await query
            .OrderBy(lr => lr.CreatedAt)
            .Select(lr => new LeaveRequestListItemViewModel
            {
                Id = lr.Id,
                LeaveTypeName = lr.LeaveType.Name,
                StartDate = lr.StartDate,
                EndDate = lr.EndDate,
                TotalDays = lr.TotalDays,
                Status = lr.Status,
                CreatedAt = lr.CreatedAt,
                EmployeeName = lr.Employee.User.FullName,
                DepartmentName = lr.Employee.Department.Name
            })
            .ToListAsync();

        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> Approve(int id)
    {
        return await UpdateStatusAsync(id, LeaveRequestStatus.Approved, "Leave request approved.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> Reject(int id)
    {
        return await UpdateStatusAsync(id, LeaveRequestStatus.Rejected, "Leave request rejected.");
    }

    private async Task<IActionResult> UpdateStatusAsync(int id, LeaveRequestStatus status, string message)
    {
        var request = await _db.LeaveRequests
            .Include(lr => lr.Employee)
            .FirstOrDefaultAsync(lr => lr.Id == id);

        if (request is null)
            return NotFound();

        if (request.Status != LeaveRequestStatus.Pending)
        {
            TempData["Error"] = "Only pending requests can be updated.";
            return RedirectToAction(nameof(Pending));
        }

        if (!await CanApproveRequestAsync(request))
            return Forbid();

        var user = await _userManager.GetUserAsync(User);
        request.Status = status;
        request.ApprovedBy = user?.FullName ?? user?.Email;
        request.ApprovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = message;
        return RedirectToAction(nameof(Pending));
    }

    private async Task<bool> CanAccessRequestAsync(LeaveRequest request)
    {
        if (User.IsInRole("Admin"))
            return true;

        if (User.IsInRole("Manager"))
        {
            var managerEmployee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
            return managerEmployee is not null
                && request.Employee.DepartmentId == managerEmployee.DepartmentId;
        }

        var employee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
        return employee is not null && request.EmployeeId == employee.Id;
    }

    private async Task<bool> CanApproveRequestAsync(LeaveRequest request)
    {
        if (User.IsInRole("Admin"))
            return true;

        if (!User.IsInRole("Manager"))
            return false;

        var managerEmployee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
        return managerEmployee is not null
            && request.Employee.DepartmentId == managerEmployee.DepartmentId;
    }

    private async Task<bool> HasOverlappingRequestAsync(int employeeId, DateOnly startDate, DateOnly endDate)
    {
        return await _db.LeaveRequests.AnyAsync(lr =>
            lr.EmployeeId == employeeId
            && (lr.Status == LeaveRequestStatus.Pending || lr.Status == LeaveRequestStatus.Approved)
            && lr.StartDate <= endDate
            && lr.EndDate >= startDate);
    }

    private async Task<LeaveRequestViewModel> BuildLeaveRequestViewModelAsync(LeaveRequestViewModel model)
    {
        model.LeaveTypes = await _db.LeaveTypes.OrderBy(lt => lt.Name).ToListAsync();
        return model;
    }
}
