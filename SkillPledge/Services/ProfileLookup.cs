using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;
using SkillPledge.Models;

namespace SkillPledge.Services;

// Loads all student profiles once per request, so views can show names
// instead of e-mail addresses without a query per card.
public class ProfileLookup(ApplicationDbContext context)
{
    private Dictionary<string, StudentProfile>? _profiles;

    public async Task<StudentProfile?> GetAsync(string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        _profiles ??= await context.StudentProfiles
            .AsNoTracking()
            .ToDictionaryAsync(p => p.UserId);

        return _profiles.GetValueOrDefault(userId);
    }
}
