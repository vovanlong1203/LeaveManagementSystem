using System.ComponentModel.DataAnnotations;
using LeaveManagementSystem.Models;

namespace LeaveManagementSystem.ViewModels;

public class LeaveRequestViewModel
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Leave Type")]
    public int LeaveTypeId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [StringLength(500)]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    public List<LeaveType> LeaveTypes { get; set; } = [];
}

public class LeaveRequestListItemViewModel
{
    public int Id { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int TotalDays { get; set; }
    public LeaveRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? EmployeeName { get; set; }
    public string? DepartmentName { get; set; }
}
