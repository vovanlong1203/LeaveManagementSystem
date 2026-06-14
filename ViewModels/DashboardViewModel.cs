using LeaveManagementSystem.Models;

namespace LeaveManagementSystem.ViewModels;

public class DashboardViewModel
{
    public string UserName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int PendingApprovalCount { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalLeaveRequests { get; set; }
    public int RemainingAnnualDays { get; set; }
    public List<LeaveRequestListItemViewModel> RecentRequests { get; set; } = [];
}
