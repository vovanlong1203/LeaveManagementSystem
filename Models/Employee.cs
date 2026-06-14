namespace LeaveManagementSystem.Models;

public class Employee
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public DateTime HireDate { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public Department Department { get; set; } = null!;

    public ICollection<LeaveRequest> LeaveRequests { get; set; }
        = new List<LeaveRequest>();
}