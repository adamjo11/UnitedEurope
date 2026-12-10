using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SkillPledge.Models;

// A pledge = one skill + a number of hours offered to a project
public class Pledge
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public IdentityUser? User { get; set; }

    public int SkillId { get; set; }
    public Skill? Skill { get; set; }

    [Range(1, 200)]
    public int Hours { get; set; }

    [MaxLength(500)]
    public string? Message { get; set; }

    public PledgeStatus Status { get; set; } = PledgeStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
