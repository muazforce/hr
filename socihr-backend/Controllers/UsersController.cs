using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using socihr_backend.Data;
using socihr_backend.Models;

namespace socihr_backend.Controllers;

[Authorize(Roles = "SuperAdmin")]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _db.Users
            .Include(u => u.Department)
            .OrderBy(u => u.Role)
            .ThenBy(u => u.Username)
            .Select(u => new
            {
                u.UserID,
                u.Username,
                u.Role,
                u.DepartmentID,
                DepartmentName = u.Department != null ? u.Department.DepartmentName : null
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "Username and password are required." });

        if (req.Username.Trim().Length < 3)
            return BadRequest(new { message = "Username must be at least 3 characters." });

        if (req.Password.Length < 4)
            return BadRequest(new { message = "Password must be at least 4 characters." });

        var exists = await _db.Users.AnyAsync(u => u.Username == req.Username);
        if (exists)
            return Conflict(new { message = "Username already taken." });

        if (req.Role == "DeptAdmin")
        {
            if (!req.DepartmentID.HasValue)
                return BadRequest(new { message = "DepartmentID is required for DeptAdmin role." });

            var deptExists = await _db.Departments.AnyAsync(d => d.DepartmentID == req.DepartmentID);
            if (!deptExists)
                return BadRequest(new { message = "Department not found." });
        }

        var user = new AppUser
        {
            UserID = Guid.NewGuid(),
            Username = req.Username.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = req.Role == "DeptAdmin" ? "DeptAdmin" : "SuperAdmin",
            DepartmentID = req.Role == "DeptAdmin" ? req.DepartmentID : null
        };

        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();

        var actorId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var actorName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "";
        Helpers.SecurityAuditLog.Write(_db, HttpContext,
            actorId != null ? Guid.Parse(actorId) : Guid.Empty, actorName,
            "user.created", $"{user.Username} ({user.Role})");
        await _db.SaveChangesAsync();

        var dept = user.DepartmentID.HasValue
            ? await _db.Departments.FindAsync(user.DepartmentID)
            : null;

        return CreatedAtAction(nameof(GetAll), new
        {
            user.UserID,
            user.Username,
            user.Role,
            user.DepartmentID,
            DepartmentName = dept?.DepartmentName
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest req)
    {
        var user = await _db.Users.Include(u => u.Department).FirstOrDefaultAsync(u => u.UserID == id);
        if (user == null) return NotFound(new { message = "User not found." });

        var selfId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (selfId == id.ToString())
            return BadRequest(new { message = "Cannot edit your own account here. Use the profile settings." });

        if (!string.IsNullOrWhiteSpace(req.Username) && req.Username != user.Username)
        {
            var taken = await _db.Users.AnyAsync(u => u.Username == req.Username && u.UserID != id);
            if (taken) return Conflict(new { message = "Username already taken." });
            user.Username = req.Username.Trim();
        }

        var passwordReset = false;
        if (!string.IsNullOrWhiteSpace(req.Password))
        {
            if (req.Password.Length < 4)
                return BadRequest(new { message = "Password must be at least 4 characters." });
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);
            passwordReset = true;
        }

        if (user.Role == "DeptAdmin" && req.DepartmentID.HasValue)
        {
            var deptExists = await _db.Departments.AnyAsync(d => d.DepartmentID == req.DepartmentID);
            if (!deptExists) return BadRequest(new { message = "Department not found." });
            user.DepartmentID = req.DepartmentID;
        }

        await _db.SaveChangesAsync();

        var updaterId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var updaterName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "";
        var changes = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(req.Username)) changes.Add($"username->{user.Username}");
        if (passwordReset) changes.Add("password reset");
        if (user.Role == "DeptAdmin" && req.DepartmentID.HasValue) changes.Add("department changed");
        Helpers.SecurityAuditLog.Write(_db, HttpContext,
            updaterId != null ? Guid.Parse(updaterId) : Guid.Empty, updaterName,
            "user.updated", $"{user.Username}: {string.Join(", ", changes)}");
        await _db.SaveChangesAsync();

        var dept = user.DepartmentID.HasValue
            ? await _db.Departments.FindAsync(user.DepartmentID)
            : null;

        return Ok(new
        {
            user.UserID,
            user.Username,
            user.Role,
            user.DepartmentID,
            DepartmentName = dept?.DepartmentName
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { message = "User not found." });

        var selfId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (selfId == id.ToString())
            return BadRequest(new { message = "Cannot delete your own account." });

        _db.Users.Remove(user);

        var deleterId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var deleterName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "";
        Helpers.SecurityAuditLog.Write(_db, HttpContext,
            deleterId != null ? Guid.Parse(deleterId) : Guid.Empty, deleterName,
            "user.deleted", $"{user.Username} ({user.Role})");
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
