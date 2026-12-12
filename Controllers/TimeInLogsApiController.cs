using IskoLib.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[ApiController]
[Route("api/timein-logs")]
[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class TimeInLogsApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public TimeInLogsApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /api/timein-logs
    [HttpGet]
    public async Task<IActionResult> GetLogs()
    {
        var visits = await _db.LibraryVisits
            .AsNoTracking()
            .OrderByDescending(v => v.TimeIn)
            .Select(v => new
            {
                v.Id,
                v.User!.LibraryId,
                v.User!.FullName,
                v.Purpose,
                v.TimeIn
            })
            .ToListAsync();

        return Ok(visits.Select(v => new
        {
            id = v.Id,
            libraryId = v.LibraryId,
            name = v.FullName,
            purpose = v.Purpose,
            timeIn = DateTime.SpecifyKind(v.TimeIn, DateTimeKind.Utc)
        }));
    }
}
