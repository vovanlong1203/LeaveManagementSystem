using System.Security.Claims;
using LeaveManagementSystem.Data;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Helpers;

public static class CurrentUserHelper
{
    public static async Task<ApplicationUser?> GetUserAsync(
        UserManager<ApplicationUser> userManager,
        ClaimsPrincipal principal)
    {
        return await userManager.GetUserAsync(principal);
    }

    public static async Task<Employee?> GetEmployeeAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        ClaimsPrincipal principal)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
            return null;

        return await db.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.UserId == user.Id);
    }

    public static int CalculateTotalDays(DateOnly startDate, DateOnly endDate)
    {
        return endDate.DayNumber - startDate.DayNumber + 1;
    }
}
