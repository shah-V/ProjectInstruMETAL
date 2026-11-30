using System.Net.Mail;

namespace Model
{
    // מחלקה סטטית שבודקת אם הנתונים של משתמש תקינים
    // נמצאת בשכבת Model, ולכן גם התצוגה וגם ה-API יכולים להשתמש בה ללא שכפול קוד
    public static class UserValidator
    {
        // קבועים לכללי התקינות: כדי לשנות כלל, משנים רק כאן וההודעה מתעדכנת אוטומטית
        public const int UsernameMinLength = 3;
        public const int UsernameMaxLength = 20;
        public const int PasswordMinLength = 8;

        // 1. בדיקת שם משתמש: מחזירה הודעת שגיאה בעברית, או מחרוזת ריקה אם הכול תקין
        public static string ValidateUsername(string? username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return "יש להקליד שם משתמש.";
            }

            string value = username.Trim();

            if (value.Length < UsernameMinLength || value.Length > UsernameMaxLength)
            {
                return $"שם המשתמש צריך להכיל בין {UsernameMinLength} ל-{UsernameMaxLength} תווים.";
            }

            // מעבר על כל התווים: מותרות רק אותיות באנגלית, ספרות וקו תחתון
            foreach (char c in value)
            {
                bool isEnglishLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                bool isDigit = c >= '0' && c <= '9';

                if (!isEnglishLetter && !isDigit && c != '_')
                {
                    return "שם המשתמש יכול להכיל רק אותיות באנגלית, ספרות וקו תחתון.";
                }
            }

            return "";
        }

        // 2. בדיקת אימייל: מבנה תקין ונקודה אחרי סימן ה-@
        public static string ValidateEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return "יש להקליד אימייל.";
            }

            string value = email.Trim();

            // מחלקה מוכנה של השפה שבודקת את המבנה הכללי של כתובת מייל
            if (!MailAddress.TryCreate(value, out MailAddress? address))
            {
                return "כתובת האימייל לא תקינה.";
            }

            // MailAddress מקבלת גם טקסט כמו "Name <a@b.com>", לכן מוודאים שהכתובת היא כל הטקסט
            if (address.Address != value)
            {
                return "כתובת האימייל לא תקינה.";
            }

            // MailAddress מקבלת גם כתובת ללא סיומת כמו a@b, לכן בודקים שיש נקודה אחרי ה-@
            int atIndex = value.IndexOf('@');
            if (value.IndexOf('.', atIndex) == -1)
            {
                return "כתובת האימייל לא תקינה.";
            }

            return "";
        }

        // 3. בדיקת סיסמה: אורך מינימלי של 8 תווים, לפחות אות אחת וספרה אחת
        public static string ValidatePassword(string? password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return "יש להקליד סיסמה.";
            }

            if (password.Length < PasswordMinLength)
            {
                return $"הסיסמה צריכה להכיל לפחות {PasswordMinLength} תווים.";
            }

            // מעבר על כל התווים: מחפשים לפחות אות אחת וספרה אחת
            bool hasLetter = false;
            bool hasDigit = false;

            foreach (char c in password)
            {
                if (char.IsLetter(c))
                {
                    hasLetter = true;
                }
                if (char.IsDigit(c))
                {
                    hasDigit = true;
                }
            }

            if (!hasLetter || !hasDigit)
            {
                return "הסיסמה צריכה להכיל לפחות אות אחת וספרה אחת.";
            }

            return "";
        }

        // 4. בדיקת אובייקט משתמש שלם (משמש את השרת): מחזירה רשימה של כל השגיאות שנמצאו
        public static List<string> Validate(User user)
        {
            List<string> errors = new List<string>();

            string error = ValidateUsername(user.Username);
            if (error != "")
            {
                errors.Add(error);
            }

            error = ValidateEmail(user.Email);
            if (error != "")
            {
                errors.Add(error);
            }

            error = ValidatePassword(user.Password);
            if (error != "")
            {
                errors.Add(error);
            }

            return errors;
        }
    }
}