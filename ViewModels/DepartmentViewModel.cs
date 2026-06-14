using System.ComponentModel.DataAnnotations;

namespace LeaveManagementSystem.ViewModels;

public class DepartmentViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Department Name")]
    public string Name { get; set; } = string.Empty;
}
