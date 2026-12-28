using Microsoft.AspNetCore.Mvc;
using DAL;
using Model;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private const int MaxImageBytes = 1024 * 1024; // מגבלת גודל תמונה: 1MB
        private readonly UserDB _userDb;

        public UsersController(UserDB userDb)
        {
            _userDb = userDb;
        }

        // GET: api/users
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _userDb.GetAllUsersAsync();
            foreach (var user in users)
            {
                user.Password = string.Empty;
            }
            return Ok(users);
        }

        // GET: api/users/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _userDb.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { message = "המשתמש לא נמצא" });

            user.Password = string.Empty;
            return Ok(user);
        }

        // GET: api/users/5/image
        [HttpGet("{id:int}/image")]
        public async Task<ActionResult<byte[]>> GetProfileImage(int id)
        {
            byte[]? image = await _userDb.GetProfileImageAsync(id);
            if (image == null)
                return NotFound();

            return Ok(image);
        }

        // PUT: api/users/5/image
        [HttpPut("{id:int}/image")]
        public async Task<IActionResult> UpdateProfileImage(int id, [FromBody] byte[] image)
        {
            if (image == null || image.Length == 0 || image.Length > MaxImageBytes)
                return BadRequest("Image must be between 1 byte and 1 MB.");

            bool updated = await _userDb.UpdateProfileImageAsync(id, image);
            if (!updated)
                return NotFound();

            return NoContent();
        }

        // GET: api/users/exists/shredder
        [HttpGet("exists/{username}")]
        public async Task<IActionResult> UsernameExists(string username)
        {
            bool exists = await _userDb.UsernameExistsAsync(username);
            return Ok(exists);
        }

        // GET: api/users/email-exists/user@metal.com
        [HttpGet("email-exists/{email}")]
        public async Task<IActionResult> EmailExists(string email)
        {
            bool exists = await _userDb.EmailExistsAsync(email);
            return Ok(exists);
        }

        // POST: api/users (הרשמה)
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] User user)
        {
            List<string> errors = UserValidator.Validate(user);
            if (errors.Count > 0)
            {
                Console.WriteLine($"[Register] Failed, invalid data: {user.Username}");
                return BadRequest(errors);
            }

            if (await _userDb.UsernameExistsAsync(user.Username))
            {
                Console.WriteLine($"[Register] Failed, username taken: {user.Username}");
                return BadRequest(new { message = "שם המשתמש כבר תפוס" });
            }

            if (await _userDb.EmailExistsAsync(user.Email))
            {
                Console.WriteLine($"[Register] Failed, email taken: {user.Email}");
                return BadRequest(new { message = "כתובת האימייל כבר קיימת במערכת" });
            }

            int newId = await _userDb.AddUserAsync(user);
            user.Id = newId;
            user.Password = string.Empty;

            return CreatedAtAction(nameof(GetById), new { id = newId }, user);
        }

        // POST: api/users/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _userDb.CheckLoginAsync(request.Username, request.Password);
            if (user == null)
                return Unauthorized(new { message = "שם משתמש או סיסמה שגויים" });

            user.Password = string.Empty;
            return Ok(user);
        }

        // PATCH: api/users/5/role?newRoleId=3
        [HttpPatch("{id}/role")]
        public async Task<IActionResult> UpdateRole(int id, [FromQuery] int newRoleId)
        {
            bool success = await _userDb.UpdateUserRoleAsync(id, newRoleId);
            if (!success)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = "תפקיד המשתמש עודכן בהצלחה" });
        }

        // PUT: api/users/5/active?isActive=false
        [HttpPut("{id:int}/active")]
        public async Task<IActionResult> SetActive(int id, [FromQuery] bool isActive)
        {
            bool updated = await _userDb.SetUserActiveAsync(id, isActive);
            if (!updated)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = isActive ? "המשתמש הופעל מחדש" : "המשתמש הועבר למצב לא פעיל" });
        }

        // PATCH: api/users/5/password
        [HttpPatch("{id}/password")]
        public async Task<IActionResult> UpdatePassword(int id, [FromBody] string newPassword)
        {
            // שימוש במתודת הבדיקה המרכזית ב-UserValidator גם לעדכון סיסמה
            string error = UserValidator.ValidatePassword(newPassword);
            if (!string.IsNullOrEmpty(error))
                return BadRequest(error);

            bool success = await _userDb.UpdatePasswordAsync(id, newPassword);
            if (!success)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = "הסיסמה עודכנה בהצלחה" });
        }

        // PATCH: api/users/5/email
        [HttpPatch("{id}/email")]
        public async Task<IActionResult> UpdateEmail(int id, [FromBody] string newEmail)
        {
            bool success = await _userDb.UpdateEmailAsync(id, newEmail);
            if (!success)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = "האימייל עודכן בהצלחה" });
        }

        // DELETE: api/users/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            bool success = await _userDb.DeleteUserAsync(id);
            if (!success)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = "המשתמש נמחק בהצלחה" });
        }

        // PATCH: api/users/5/soft-delete
        [HttpPatch("{id}/soft-delete")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            bool success = await _userDb.SoftDeleteUserAsync(id);
            if (!success)
                return NotFound(new { message = "המשתמש לא נמצא" });

            return Ok(new { message = "המשתמש הועבר למצב לא פעיל" });
        }

        // GET: api/users/count-by-role
        [HttpGet("count-by-role")]
        public async Task<IActionResult> GetCountByRole()
        {
            var counts = await _userDb.GetCountByRoleAsync();
            return Ok(counts);
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}