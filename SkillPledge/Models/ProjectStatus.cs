using System.ComponentModel.DataAnnotations;

namespace SkillPledge.Models;

// Stored as text in the database (see ApplicationDbContext)
public enum ProjectStatus
{
    Open,
    [Display(Name = "In progress")]
    InProgress,
    Completed
}
