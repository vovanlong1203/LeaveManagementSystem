using System.ComponentModel.DataAnnotations;

namespace LeaveManagementSystem.ViewModels;

public class EmployeeViewModel
{
    public int Id { get; set; }

    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Employee Code")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required]
    [Display(Name = "Role")]
    public string Role { get; set; } = "Employee";

    public List<DepartmentViewModel> Departments { get; set; } = [];
    public List<string> AvailableRoles { get; set; } = ["Employee", "Manager"];
}

public class EmployeeListItemViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
