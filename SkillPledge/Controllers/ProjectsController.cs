using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;
using SkillPledge.Models;
using SkillPledge.Services;
using SkillPledge.ViewModels;

namespace SkillPledge.Controllers;

public class ProjectsController(
    ApplicationDbContext context,
    UserManager<IdentityUser> userManager,
    ProjectImageStore images) : Controller
{
    // GET: /Projects?search=...&skillId=...&sort=... – cards with search, skill filter and sort
    public async Task<IActionResult> Index(string? search, int? skillId, ProjectCategory? category, string? sort)
    {
        IQueryable<Project> query = context.Projects
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.SkillsNeeded)
            .Include(p => p.Pledges);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Description.Contains(term));
        }

        if (skillId is not null)
        {
            query = query.Where(p => p.SkillsNeeded.Any(s => s.Id == skillId));
        }

        if (category is not null)
        {
            query = query.Where(p => p.Category == category);
        }

        // newest (default), deadline = soonest first, pledges = most pledges first
        query = sort switch
        {
            "deadline" => query.OrderBy(p => p.Deadline).ThenByDescending(p => p.CreatedAt),
            "pledges" => query.OrderByDescending(p => p.Pledges.Count(pl => pl.Status == PledgeStatus.Accepted)).ThenByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var model = new ProjectIndexViewModel
        {
            Projects = await query.AsSplitQuery().ToListAsync(),
            Search = search,
            SkillId = skillId,
            Category = category,
            Sort = sort is "deadline" or "pledges" ? sort : "newest",
            Skills = await context.Skills.AsNoTracking().OrderBy(s => s.Name).ToListAsync()
        };

        return View(model);
    }

    // GET: /Projects/Details/5 – description and pledges; unknown id returns 404
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await context.Projects
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.SkillsNeeded)
            .Include(p => p.Pledges).ThenInclude(pl => pl.User)
            .Include(p => p.Pledges).ThenInclude(pl => pl.Skill)
            .Include(p => p.Comments).ThenInclude(c => c.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        return View(project);
    }

    // GET: /Projects/Create
    [Authorize]
    public async Task<IActionResult> Create()
    {
        var model = new ProjectFormViewModel
        {
            Deadline = ProjectRules.Today.AddDays(30)
        };
        await LoadSkillsAsync(model);
        return View(model);
    }

    // POST: /Projects/Create
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormViewModel model)
    {
        model.Id = 0;

        if (model.Deadline <= ProjectRules.Today)
        {
            ModelState.AddModelError(nameof(model.Deadline), "The deadline must be in the future.");
        }

        var skills = await GetSelectedSkillsAsync(model);
        ValidateImage(model);

        if (!ModelState.IsValid)
        {
            await LoadSkillsAsync(model);
            return View(model);
        }

        var project = new Project
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            Deadline = model.Deadline,
            Status = ProjectStatus.Open,
            Category = model.Category,
            OwnerId = userManager.GetUserId(User)!,
            SkillsNeeded = skills
        };

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        if (model.Image is not null)
        {
            await images.SaveAsync(project.Id, model.Image);
        }

        TempData["Success"] = $"Project \"{project.Title}\" was posted.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // GET: /Projects/Edit/5 – only the owner
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await context.Projects
            .AsNoTracking()
            .Include(p => p.SkillsNeeded)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (project.OwnerId != userManager.GetUserId(User))
        {
            return Forbid();
        }

        var model = new ProjectFormViewModel
        {
            Id = project.Id,
            Title = project.Title,
            Description = project.Description,
            Deadline = project.Deadline,
            Status = project.Status,
            Category = project.Category,
            SelectedSkillIds = project.SkillsNeeded.Select(s => s.Id).ToList(),
            CurrentImageUrl = images.GetUrl(project.Id)
        };
        await LoadSkillsAsync(model);
        return View(model);
    }

    // POST: /Projects/Edit/5 – only the owner, can also change the status
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProjectFormViewModel model)
    {
        var project = await context.Projects
            .Include(p => p.SkillsNeeded)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (project.OwnerId != userManager.GetUserId(User))
        {
            return Forbid();
        }

        model.Id = id;

        // The deadline cannot be moved into the past (an unchanged old deadline is allowed)
        if (model.Deadline != project.Deadline && model.Deadline < ProjectRules.Today)
        {
            ModelState.AddModelError(nameof(model.Deadline), "The deadline cannot be moved into the past.");
        }

        var skills = await GetSelectedSkillsAsync(model);
        ValidateImage(model);

        if (!ModelState.IsValid)
        {
            model.CurrentImageUrl = images.GetUrl(id);
            await LoadSkillsAsync(model);
            return View(model);
        }

        project.Title = model.Title.Trim();
        project.Description = model.Description.Trim();
        project.Deadline = model.Deadline;
        project.Status = model.Status;
        project.Category = model.Category;

        // Replace the needed skills with the selection
        project.SkillsNeeded.Clear();
        project.SkillsNeeded.AddRange(skills);

        await context.SaveChangesAsync();

        if (model.Image is not null)
        {
            await images.SaveAsync(project.Id, model.Image);
        }
        else if (model.RemoveImage)
        {
            images.Delete(project.Id);
        }

        TempData["Success"] = "Your changes were saved.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // GET: /Projects/Delete/5 – confirmation page, only the owner
    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await context.Projects
            .AsNoTracking()
            .Include(p => p.Pledges)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (project.OwnerId != userManager.GetUserId(User))
        {
            return Forbid();
        }

        return View(project);
    }

    // POST: /Projects/Delete/5 – its pledges are deleted too (cascade)
    [HttpPost, ActionName("Delete")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var project = await context.Projects.FirstOrDefaultAsync(p => p.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (project.OwnerId != userManager.GetUserId(User))
        {
            return Forbid();
        }

        context.Projects.Remove(project);
        await context.SaveChangesAsync();
        images.Delete(project.Id);

        TempData["Success"] = $"Project \"{project.Title}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Loads the selected skills and adds a model error if one does not exist
    private async Task<List<Skill>> GetSelectedSkillsAsync(ProjectFormViewModel model)
    {
        var ids = model.SelectedSkillIds.Distinct().ToList();
        var skills = await context.Skills.Where(s => ids.Contains(s.Id)).ToListAsync();

        if (skills.Count != ids.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose skills from the list.");
        }

        return skills;
    }

    // Adds a model error when the uploaded picture is not allowed
    private void ValidateImage(ProjectFormViewModel model)
    {
        if (model.Image is null)
        {
            return;
        }

        var error = ProjectImageStore.Validate(model.Image);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(model.Image), error);
        }
    }

    private async Task LoadSkillsAsync(ProjectFormViewModel model)
    {
        model.AvailableSkills = await context.Skills.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
    }
}
