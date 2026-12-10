using SkillPledge.Models;

namespace SkillPledge.ViewModels;

// "Track bar": how many projects are supported and how many of them are finished
public record TrackRecord(int Supported, int Finished)
{
    public int InProgress => Supported - Finished;

    public int FinishedPercent => Supported == 0 ? 0 : Finished * 100 / Supported;

    // Projects a student backed with an accepted pledge; finished = status Completed
    public static TrackRecord FromPledges(IEnumerable<Pledge> pledges)
    {
        var projects = pledges
            .Where(p => p.Status == PledgeStatus.Accepted && p.Project is not null)
            .Select(p => p.Project!)
            .DistinctBy(p => p.Id)
            .ToList();

        return new TrackRecord(projects.Count, projects.Count(p => p.Status == ProjectStatus.Completed));
    }
}
