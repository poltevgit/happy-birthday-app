using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HB.Data;
using HB.Models;

namespace HB.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PersonsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PersonsController(AppDbContext context)
        {
            _context = context;
        }

        // ==================== ОСНОВНЫЕ МЕТОДЫ CRUD ====================

        // GET: api/Persons
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Person>>> GetPersons()
        {
            return await _context.Persons.ToListAsync();
        }

        // GET: api/Persons/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Person>> GetPerson(int id)
        {
            var person = await _context.Persons.FindAsync(id);

            if (person == null)
            {
                return NotFound();
            }

            return person;
        }

        // POST: api/Persons
        [HttpPost]
        public async Task<ActionResult<Person>> PostPerson(Person person)
        {
            _context.Persons.Add(person);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetPerson), new { id = person.Id }, person);
        }

        // PUT: api/Persons/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutPerson(int id, Person person)
        {
            if (id != person.Id)
            {
                return BadRequest();
            }

            _context.Entry(person).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PersonExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // DELETE: api/Persons/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePerson(int id)
        {
            var person = await _context.Persons.FindAsync(id);
            if (person == null)
            {
                return NotFound();
            }

            _context.Persons.Remove(person);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool PersonExists(int id)
        {
            return _context.Persons.Any(e => e.Id == id);
        }

        // ==================== МЕТОДЫ ДЛЯ ДНЕЙ РОЖДЕНИЯ ====================

        // GET: api/Persons/today
        [HttpGet("today")]
        public async Task<ActionResult<IEnumerable<Person>>> GetTodayBirthdays()
        {
            var today = DateTime.Today;
            var birthdays = await _context.Persons
                .Where(p => p.BirthDate.Month == today.Month && p.BirthDate.Day == today.Day)
                .ToListAsync();

            return Ok(birthdays);
        }

        // GET: api/Persons/upcoming?days=7
        [HttpGet("upcoming")]
        public async Task<ActionResult<IEnumerable<Person>>> GetUpcomingBirthdays([FromQuery] int days = 7)
        {
            var today = DateTime.Today;
            var upcoming = new List<Person>();

            for (int i = 0; i < days; i++)
            {
                var date = today.AddDays(i);
                var birthdaysOnDate = await _context.Persons
                    .Where(p => p.BirthDate.Month == date.Month && p.BirthDate.Day == date.Day)
                    .ToListAsync();

                upcoming.AddRange(birthdaysOnDate);
            }

            return Ok(upcoming);
        }

        // GET: api/Persons/next
        [HttpGet("next")]
        public async Task<ActionResult<object>> GetNextBirthday()
        {
            var today = DateTime.Today;
            var allPersons = await _context.Persons.ToListAsync();

            if (allPersons.Count == 0)
            {
                return NotFound("Нет именинников");
            }

            var nextPerson = allPersons
                .Select(p => new
                {
                    Person = p,
                    NextBirthday = GetNextBirthdayDate(p.BirthDate, today)
                })
                .OrderBy(x => x.NextBirthday)
                .FirstOrDefault();

            return Ok(new
            {
                Person = nextPerson.Person,
                NextBirthday = nextPerson.NextBirthday,
                DaysUntil = (nextPerson.NextBirthday - today).Days
            });
        }

        private DateTime GetNextBirthdayDate(DateTime birthDate, DateTime today)
        {
            var nextBirthday = new DateTime(today.Year, birthDate.Month, birthDate.Day);

            if (nextBirthday < today)
            {
                nextBirthday = nextBirthday.AddYears(1);
            }

            if (birthDate.Month == 2 && birthDate.Day == 29 && !DateTime.IsLeapYear(nextBirthday.Year))
            {
                nextBirthday = new DateTime(nextBirthday.Year, 3, 1);
            }

            return nextBirthday;
        }

        // GET: api/Persons/birthday-month?month=10
        [HttpGet("birthday-month")]
        public async Task<ActionResult<IEnumerable<Person>>> GetByBirthdayMonth([FromQuery] int month)
        {
            if (month < 1 || month > 12)
            {
                return BadRequest("Месяц должен быть от 1 до 12");
            }

            var birthdays = await _context.Persons
                .Where(p => p.BirthDate.Month == month)
                .OrderBy(p => p.BirthDate.Day)
                .ToListAsync();

            return Ok(birthdays);
        }

        // ==================== МЕТОДЫ ДЛЯ ФОТОГРАФИЙ ====================

        // POST: api/Persons/{id}/photo
        [HttpPost("{id}/photo")]
        public async Task<IActionResult> UploadPhoto(int id, IFormFile file)
        {
            var person = await _context.Persons.FindAsync(id);
            if (person == null)
            {
                return NotFound($"Именинник с ID {id} не найден");
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest("Файл не выбран");
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest("Разрешены только изображения: JPG, JPEG, PNG, GIF");
            }

            if (file.Length > 5 * 1024 * 1024)
            {
                return BadRequest("Файл слишком большой. Максимальный размер: 5 МБ");
            }

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            person.PhotoPath = $"/uploads/{uniqueFileName}";
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Фото успешно загружено",
                photoPath = person.PhotoPath,
                person = person
            });
        }

        // GET: api/Persons/{id}/photo
        [HttpGet("{id}/photo")]
        public async Task<IActionResult> GetPhoto(int id)
        {
            var person = await _context.Persons.FindAsync(id);
            if (person == null)
            {
                return NotFound($"Именинник с ID {id} не найден");
            }

            if (string.IsNullOrEmpty(person.PhotoPath))
            {
                return NotFound("Фото не загружено");
            }

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", person.PhotoPath.TrimStart('/'));
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("Файл не найден");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var contentType = GetContentType(filePath);
            return File(fileBytes, contentType);
        }

        private string GetContentType(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }
    }
}