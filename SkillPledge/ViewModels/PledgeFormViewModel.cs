using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SkillPledge.Models;

namespace SkillPledge.ViewModels;

// Data of the "Offer your knowledge" form
public class PledgeFormViewModel
{
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Choose a skill.")]
    [Display(Name = "Skill")]
    public int? SkillId { get; set; }

    [Range(1, 200, ErrorMessage = "Hours must be between 1 and 200.")]
    public int Hours { get; set; } = 5;

    [MaxLength(500)]
    public string? Message { get; set; }

    // Filled by the controller, not by the form
    [ValidateNever]
    public string ProjectTitle { get; set; } = string.Empty;

    [ValidateNever]
    public List<Skill> AvailableSkills { get; set; } = [];
}
