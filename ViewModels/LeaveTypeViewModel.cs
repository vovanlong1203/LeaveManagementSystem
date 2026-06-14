using System.ComponentModel.DataAnnotations;

namespace LeaveManagementSystem.ViewModels;

public class LeaveTypeViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Leave Type Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0, 365)]
    [Display(Name = "Days Per Year")]
    public int DaysPerYear { get; set; }
}
