using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs.Create;
using MovieApi.DTOs.Read;
using MovieApi.Mapping;
using MovieApi.Models;

[Route("api/[controller]")]
[ApiController]
public class RolesController : ControllerBase
{
    private readonly MovieApiContext _context;

    public RolesController(MovieApiContext context)
    {
        _context = context;
    }

    // GET: api/Role
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoleDto>>> GetRole()
    {
        var roles = await _context.Roles.AsNoTracking().Include(role => role.Actor).ToListAsync();

        return roles.Select(DtoMapper.RoleToDto).ToList();
    }

    // GET: api/Role/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RoleDto>> GetRole(int id)
    {
        var role = await _context
            .Roles.AsNoTracking()
            .Include(role => role.Actor)
            .FirstOrDefaultAsync(role => role.Id == id);

        if (role is null)
        {
            return NotFound();
        }

        return DtoMapper.RoleToDto(role);
    }

    // PUT: api/Role/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutRole(int id, RoleCreateDto dto)
    {
        var role = await _context.Roles.FindAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        if (!await _context.Movies.AnyAsync(movie => movie.Id == dto.MovieId))
        {
            return NotFound($"Movie {dto.MovieId} was not found.");
        }

        if (!await _context.Actors.AnyAsync(actor => actor.Id == dto.ActorId))
        {
            return NotFound($"Actor {dto.ActorId} was not found.");
        }

        role.MovieId = dto.MovieId;
        role.ActorId = dto.ActorId;
        role.CharacterName = dto.CharacterName;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // POST: api/Role
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<RoleDto>> PostRole(RoleCreateDto dto)
    {
        var movie = await _context.Movies.FindAsync(dto.MovieId);
        if (movie is null)
        {
            return NotFound($"Movie {dto.MovieId} was not found.");
        }

        var actor = await _context.Actors.FindAsync(dto.ActorId);
        if (actor is null)
        {
            return NotFound($"Actor {dto.ActorId} was not found.");
        }

        var role = new Role
        {
            MovieId = movie.Id,
            Actor = actor,
            CharacterName = dto.CharacterName,
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetRole), new { id = role.Id }, DtoMapper.RoleToDto(role));
    }

    // DELETE: api/Role/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRole(int? id)
    {
        var role = await _context.Roles.FindAsync(id);
        if (role == null)
        {
            return NotFound();
        }

        _context.Roles.Remove(role);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
