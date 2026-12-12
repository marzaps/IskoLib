
using IskoLib.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/students")]
[ApiController]
public class StudentsApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public StudentsApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /api/students
    [HttpGet]
    public async Task<IActionResult> GetStudents()
    {
        var students = await _db.Users
            .Where(u => u.StudentNumber != "" && u.StudentNumber != "ADMIN")
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                libraryId = u.LibraryId,
                name = u.FullName,
                studentNumber = u.StudentNumber,
                college = u.College,
                program = u.Program,
                yearSection = u.YearLevel,
                email = u.Email
            })
            .ToListAsync();

        Console.WriteLine("Students: ");

        return Ok(students);
    }
}
