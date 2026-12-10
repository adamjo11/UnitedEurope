using SkillPledge.Models;

namespace SkillPledge.ViewModels;

// Public profile page: who the student is, their projects and the knowledge they offered
public class ProfilePageViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public StudentProfile? Profile { get; set; }
    public bool IsMe { get; set; }
    public List<Project> Projects { get; set; } = [];
    public List<Pledge> AcceptedPledges { get; set; } = [];

    public int HoursOffered => AcceptedPledges.Sum(p => p.Hours);

    public TrackRecord Track => TrackRecord.FromPledges(AcceptedPledges);
}
