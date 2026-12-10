using Identity.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Identity.Api.Domain;

namespace Identity.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "Admin")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IdentityDbContext _db;
    public AdminUsersController(IdentityDbContext db) => _db = db;

    /// <summary>
    /// Provisions a doctor login from the Admin workflow. The role is fixed to Doctor; callers cannot
    /// assign an arbitrary role through this endpoint.
    /// </summary>
    [HttpPost("doctors")]
    public Task<IActionResult> CreateDoctor([FromBody] CreateDoctorAccountRequest request, CancellationToken ct)
    {
        return CreateAccountAsync(request, "Doctor", ct);
    }

    /// <summary>
    /// Provisions a QA reviewer login. QA users review doctors' examinations before payment and final submission.
    /// </summary>
    [HttpPost("qa")]
    public Task<IActionResult> CreateQa([FromBody] CreateDoctorAccountRequest request, CancellationToken ct)
    {
        return CreateAccountAsync(request, "QA", ct);
    }

    // Shared by the Doctor and QA provisioning endpoints so both enforce the same validation rules.
    private async Task<IActionResult> CreateAccountAsync(CreateDoctorAccountRequest request, string roleName, CancellationToken ct)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        var fullName = request.FullName?.Trim();

        if (string.IsNullOrWhiteSpace(email) || email.Length > 320 ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            return BadRequest(new { error = "A valid email address is required." });

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 200)
            return BadRequest(new { error = "Doctor full name is required and must be at most 200 characters." });

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 ||
            request.Password.Length > 100)
            return BadRequest(new { error = "Initial password must be between 8 and 100 characters." });

        if (await _db.Users.AnyAsync(x => x.Email == email, ct))
            return Conflict(new { error = "Email is already registered." });

        var role = await _db.Roles.SingleOrDefaultAsync(x => x.Name == roleName, ct);
        if (role is null)
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = roleName + " role has not been seeded." });

        //var user = User.Create(email, request.Password, fullName, role.Id, new MediCare.Common.Time.SystemClock());
        var user = Identity.Api.Domain.User.Create(email, request.Password, fullName, role.Id, new MediCare.Common.Time.SystemClock());
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = user.Id },
            new { id = user.Id, email = user.Email, fullName = user.FullName, role = role.Name });
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? q, CancellationToken ct)
    {
        var query = _db.Users.AsNoTracking().Include(x => x.Role).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Email.Contains(term) || x.FullName.Contains(term));
        }

        var users = await query.OrderBy(x => x.Email)
            .Select(x => new AdminUserDto(x.Id, x.Email, x.FullName, x.Role.Name, x.CreatedAt))
            .Take(500)
            .ToListAsync(ct);
        return Ok(new { items = users, total = users.Count });
    }

    /// <summary>
    /// Compensating cleanup for a doctor account provisioned by the Admin create-doctor workflow.
    /// Only Doctor-role accounts can be removed through this route.
    /// </summary>
    [HttpDelete("doctors/{id:guid}")]
    public async Task<IActionResult> DeleteDoctorAccount(Guid id, CancellationToken ct)
    {
        var user = await _db.Users.Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();
        if (user.Role.Name != "Doctor")
            return BadRequest(new { error = "Only Doctor accounts can be deleted through this endpoint." });

        await _db.RefreshTokens.Where(x => x.UserId == id).ExecuteDeleteAsync(ct);
        _db.Users.Remove(user);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(x => x.Role)
            .Where(x => x.Id == id)
            .Select(x => new AdminUserDto(x.Id, x.Email, x.FullName, x.Role.Name, x.CreatedAt))
            .SingleOrDefaultAsync(ct);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAdminUserRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 320 ||
            !request.Email.Contains('@') || string.IsNullOrWhiteSpace(request.FullName) ||
            request.FullName.Trim().Length > 200)
            return BadRequest(new { error = "Valid email and full name are required." });

        var user = await _db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(x => x.Id != id && x.Email == email, ct))
            return Conflict(new { error = "Email is already assigned to another account." });

        var role = await _db.Roles.SingleOrDefaultAsync(x => x.Name == request.Role, ct);
        if (role is null) return BadRequest(new { error = "Role must be Patient, Doctor, QA or Admin." });

        // Prevent an administrator from accidentally removing the last administrator account.
        if (user.Role.Name == "Admin" && role.Name != "Admin")
        {
            var adminCount = await _db.Users.CountAsync(x => x.Role.Name == "Admin", ct);
            if (adminCount <= 1)
                return Conflict(new { error = "The last administrator cannot be demoted." });
        }

        user.UpdateProfile(email, request.FullName, role.Id);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public sealed record AdminUserDto(Guid Id, string Email, string FullName, string Role, DateTime CreatedAt);
public sealed record UpdateAdminUserRequest(string Email, string FullName, string Role);

public sealed record CreateDoctorAccountRequest(string Email, string Password, string FullName);
