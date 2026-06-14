namespace LeaveManagementSystem.Models;

public class LeaveType
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int DaysPerYear { get; set; }

    public ICollection<LeaveRequest> LeaveRequests { get; set; }
        = new List<LeaveRequest>();
}
