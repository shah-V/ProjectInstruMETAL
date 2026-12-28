using Model;

namespace View.Services
{
    public class UserSession
    {
        public int UserId { get; private set; }
        public string Username { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public int RoleId { get; private set; }
        public string RoleName { get; private set; } = string.Empty;
        public string ProfileImageUrl { get; private set; } = string.Empty;

        public bool IsLoggedIn => UserId > 0;

        public event Action? OnChange;

        public void Login(User user)
        {
            UserId = user.Id;
            Username = user.Username;
            Email = user.Email;
            RoleId = user.RoleId;
            RoleName = user.RoleName;
            ProfileImageUrl = string.Empty; // מתאפס עד שהתמונה של המשתמש הנוכחי נטענת מה-API

            OnChange?.Invoke();
        }

        // המרת מערך בתים לכתובת data URL שתגית img יודעת להציג
        public void SetProfileImage(byte[]? image)
        {
            if (image == null || image.Length == 0)
            {
                ProfileImageUrl = string.Empty;
            }
            else
            {
                ProfileImageUrl = "data:image/jpeg;base64," + Convert.ToBase64String(image);
            }

            OnChange?.Invoke();
        }

        public void Logout()
        {
            UserId = 0;
            Username = string.Empty;
            Email = string.Empty;
            RoleId = 0;
            RoleName = string.Empty;
            ProfileImageUrl = string.Empty;

            OnChange?.Invoke();
        }
    }
}