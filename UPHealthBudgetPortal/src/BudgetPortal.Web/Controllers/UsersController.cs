using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using BudgetPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly AppDbContext _db;
    private readonly LookupService _lookup;

    public UsersController(UserManager<ApplicationUser> users, AppDbContext db, LookupService lookup)
    {
        _users = users;
        _db = db;
        _lookup = lookup;
    }

    public async Task<IActionResult> Index(string? role, string? q)
    {
        var list = await _users.Users.Include(u => u.Facility!).ThenInclude(f => f.District).Include(u => u.Vendor)
            .OrderBy(u => u.UserName).ToListAsync();
        var roleMap = await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id select new { ur.UserId, r.Name })
            .ToListAsync();
        var rows = list.Select(u => (User: u, Role: roleMap.FirstOrDefault(x => x.UserId == u.Id)?.Name ?? "-")).ToList();
        if (!string.IsNullOrEmpty(role)) rows = rows.Where(r => r.Role == role).ToList();
        if (!string.IsNullOrWhiteSpace(q))
            rows = rows.Where(r => (r.User.UserName ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) || r.User.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        ViewBag.Role = role;
        ViewBag.Q = q;
        return View(rows);
    }

    public async Task<IActionResult> Edit(string? id, string? role)
    {
        var vm = new UserVm { Role = role ?? Roles.Facility };
        if (id != null)
        {
            var u = await _users.FindByIdAsync(id);
            if (u == null) return NotFound();
            vm = new UserVm
            {
                Id = u.Id, UserName = u.UserName!, FullName = u.FullName, FacilityId = u.FacilityId, VendorId = u.VendorId,
                PhoneNumber = u.PhoneNumber, Email = u.Email, IsActive = u.IsActive,
                Role = (await _users.GetRolesAsync(u)).FirstOrDefault() ?? ""
            };
        }
        await Fill(vm);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(UserVm vm)
    {
        if (!Roles.All.Contains(vm.Role)) ModelState.AddModelError(nameof(vm.Role), "Role chunein.");
        if (vm.Role == Roles.Facility && vm.FacilityId == null) ModelState.AddModelError(nameof(vm.FacilityId), "CMS/CMO user ke liye chikitsalay chunein.");
        if (vm.Role == Roles.Vendor && vm.VendorId == null) ModelState.AddModelError(nameof(vm.VendorId), "Vendor user ke liye vendor chunein.");
        if (vm.Id == null && string.IsNullOrWhiteSpace(vm.Password)) ModelState.AddModelError(nameof(vm.Password), "Naye user ka password bharein.");
        vm.UserName = (vm.UserName ?? "").Trim();
        if (vm.Id == null && vm.UserName.Length > 0 && await _users.FindByNameAsync(vm.UserName) != null) ModelState.AddModelError(nameof(vm.UserName), "Yeh User ID pehle se hai.");
        if (!ModelState.IsValid) { await Fill(vm); return View(vm); }

        // Role ke hisaab se sirf sahi link rakho.
        if (vm.Role != Roles.Facility) vm.FacilityId = null;
        if (vm.Role != Roles.Vendor) vm.VendorId = null;

        ApplicationUser u;
        IdentityResult res;
        if (vm.Id == null)
        {
            u = new ApplicationUser { UserName = vm.UserName };
            Map(vm, u);
            res = await _users.CreateAsync(u, vm.Password!);
        }
        else
        {
            u = await _users.FindByIdAsync(vm.Id) ?? throw new InvalidOperationException();
            if (u.UserName == User.Identity!.Name && (!vm.IsActive || vm.Role != Roles.Admin))
            {
                ModelState.AddModelError("", "Aap apna khud ka admin role / account band nahi kar sakte.");
                await Fill(vm);
                return View(vm);
            }
            Map(vm, u);
            res = await _users.UpdateAsync(u);
            if (res.Succeeded && !string.IsNullOrWhiteSpace(vm.Password))
            {
                var token = await _users.GeneratePasswordResetTokenAsync(u);
                res = await _users.ResetPasswordAsync(u, token, vm.Password);
            }
        }
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors) ModelState.AddModelError("", e.Description);
            await Fill(vm);
            return View(vm);
        }

        var current = await _users.GetRolesAsync(u);
        if (!current.SequenceEqual(new[] { vm.Role }))
        {
            await _users.RemoveFromRolesAsync(u, current);
            await _users.AddToRoleAsync(u, vm.Role);
        }
        // Role/link badla ho to purani login cookie bekaar ho jaye.
        await _users.UpdateSecurityStampAsync(u);

        TempData["ok"] = $"User '{u.UserName}' saved.";
        return RedirectToAction(nameof(Index));
    }

    private static void Map(UserVm vm, ApplicationUser u)
    {
        u.FullName = vm.FullName;
        u.FacilityId = vm.FacilityId;
        u.VendorId = vm.VendorId;
        u.PhoneNumber = vm.PhoneNumber;
        u.Email = vm.Email;
        u.IsActive = vm.IsActive;
    }

    private async Task Fill(UserVm vm)
    {
        ViewBag.Facilities = await _lookup.Facilities(vm.FacilityId);
        ViewBag.Vendors = await _lookup.Vendors(vm.VendorId);
    }
}
