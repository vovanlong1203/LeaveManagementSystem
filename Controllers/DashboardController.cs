using LeaveManagementSystem.Data;
using LeaveManagementSystem.Helpers;
using LeaveManagementSystem.Models;
using LeaveManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return RedirectToAction("Login", "Account");

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? "Employee";

        var model = new DashboardViewModel
        {
            UserName = user.FullName,
            Role = primaryRole
        };

        if (primaryRole == "Admin")
        {
            model.TotalEmployees = await _db.Employees.CountAsync();
            model.TotalDepartments = await _db.Departments.CountAsync();
            model.TotalLeaveRequests = await _db.LeaveRequests.CountAsync();
            model.PendingApprovalCount = await _db.LeaveRequests.CountAsync(lr => lr.Status == LeaveRequestStatus.Pending);
            model.RecentRequests = await GetRecentRequestsAsync();
        }
        else if (primaryRole == "Manager")
        {
            var managerEmployee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
            if (managerEmployee is not null)
            {
                var departmentEmployeeIds = await _db.Employees
                    .Where(e => e.DepartmentId == managerEmployee.DepartmentId)
                    .Select(e => e.Id)
                    .ToListAsync();

                model.PendingApprovalCount = await _db.LeaveRequests
                    .CountAsync(lr => lr.Status == LeaveRequestStatus.Pending
                        && departmentEmployeeIds.Contains(lr.EmployeeId));

                model.RecentRequests = await _db.LeaveRequests
                    .Include(lr => lr.LeaveType)
                    .Include(lr => lr.Employee).ThenInclude(e => e.User)
                    .Include(lr => lr.Employee).ThenInclude(e => e.Department)
                    .Where(lr => departmentEmployeeIds.Contains(lr.EmployeeId))
                    .OrderByDescending(lr => lr.CreatedAt)
                    .Take(5)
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
            }
        }
        else
        {
            var employee = await CurrentUserHelper.GetEmployeeAsync(_db, _userManager, User);
            if (employee is not null)
            {
                var annualLeaveType = await _db.LeaveTypes.FirstOrDefaultAsync(lt => lt.Name == "Annual");
                var usedAnnualDays = await _db.LeaveRequests
                    .Where(lr => lr.EmployeeId == employee.Id
                        && lr.Status == LeaveRequestStatus.Approved
                        && annualLeaveType != null
                        && lr.LeaveTypeId == annualLeaveType.Id)
                    .SumAsync(lr => lr.TotalDays);

                model.RemainingAnnualDays = (annualLeaveType?.DaysPerYear ?? 0) - usedAnnualDays;

                model.RecentRequests = await _db.LeaveRequests
                    .Include(lr => lr.LeaveType)
                    .Where(lr => lr.EmployeeId == employee.Id)
                    .OrderByDescending(lr => lr.CreatedAt)
                    .Take(5)
                    .Select(lr => new LeaveRequestListItemViewModel
                    {
                        Id = lr.Id,
                        LeaveTypeName = lr.LeaveType.Name,
                        StartDate = lr.StartDate,
                        EndDate = lr.EndDate,
                        TotalDays = lr.TotalDays,
                        Status = lr.Status,
                        CreatedAt = lr.CreatedAt
                    })
                    .ToListAsync();
            }
        }

        return View(model);
    }

    [Authorize(Policy = "AdminOnly")]
    public IActionResult AdminOnly()
    {
        return View();
    }

    private async Task<List<LeaveRequestListItemViewModel>> GetRecentRequestsAsync()
    {
        return await _db.LeaveRequests
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Employee).ThenInclude(e => e.User)
            .Include(lr => lr.Employee).ThenInclude(e => e.Department)
            .OrderByDescending(lr => lr.CreatedAt)
            .Take(5)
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
    }
}
