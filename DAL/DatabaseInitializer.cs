using MySql.Data.MySqlClient;

namespace DAL
{
    public static class DatabaseInitializer
    {
        private const string DatabaseName = "instruMETALDB";

        // מתודה ראשית להרצת כל שלבי האתחול
        public static async Task InitializeAsync(string connectionString, string serverConnectionString)
        {
            // 1. יצירת בסיס הנתונים מול השרת הכללי
            await CreateDatabaseAsync(serverConnectionString);

            // 2. הבטחה שמחרוזת החיבור לשלבים הבאים תכיל את instruMETALDB
            string dbConnectionString = connectionString.Contains("Database=", StringComparison.OrdinalIgnoreCase)
                ? connectionString
                : connectionString.TrimEnd(';') + $";Database={DatabaseName};";

            // 3. הרצת יצירת הטבלאות, עדכון עמודות חסרות והזנת נתוני הבדיקה בתוך instruMETALDB
            await CreateTablesAsync(dbConnectionString);
            await AddProfileImageColumnAsync(dbConnectionString);
            await AddBandImageColumnAsync(dbConnectionString); // <--- הפונקציה החדשה
            await SeedRolesAsync(dbConnectionString);
            await SeedUsersAsync(dbConnectionString);
            await SeedCatalogAsync(dbConnectionString);

            // הודעה על סיום כל שלבי האתחול בהצלחה
            Console.WriteLine("[DB] Initialization finished, the server is ready for requests");
        }

        // יצירת בסיס הנתונים instruMETALDB במידה ואינו קיים בשרת
        private static async Task CreateDatabaseAsync(string serverConnectionString)
        {
            using var conn = new MySqlConnection(serverConnectionString);
            Console.WriteLine("[DB] Connecting to the MySQL server...");
            await conn.OpenAsync();
            Console.WriteLine("[DB] Connected to the server");

            // בדיקה מול טבלת המערכת של MySQL האם בסיס הנתונים כבר קיים
            string existsSql = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @Name;";
            using var existsCmd = new MySqlCommand(existsSql, conn);
            existsCmd.Parameters.AddWithValue("@Name", DatabaseName);
            long existing = Convert.ToInt64(await existsCmd.ExecuteScalarAsync());

            string sql = $"CREATE DATABASE IF NOT EXISTS {DatabaseName};";
            using var cmd = new MySqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync();

            if (existing > 0)
            {
                Console.WriteLine($"[DB] Database {DatabaseName} already exists");
            }
            else
            {
                Console.WriteLine($"[DB] Created new database: {DatabaseName}");
            }
        }

        // יצירת 7 הטבלאות של המערכת לפי סדר התלויות (מפתח זר)
        private static async Task CreateTablesAsync(string connectionString)
        {
            using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync();

            // מערך שאילתות יצירה - כל טבלה בנפרד
            string[] createTableQueries = new string[]
            {
                // 1. טבלת תפקידים (Roles)
                @"CREATE TABLE IF NOT EXISTS Roles (
                    RoleID INT AUTO_INCREMENT PRIMARY KEY,
                    RoleName VARCHAR(50) NOT NULL UNIQUE
                );",

                // 2. טבלת משתמשים (Users) - כולל IsActive, ProfileImage ו-CreatedAt
                @"CREATE TABLE IF NOT EXISTS Users (
                    UserID INT AUTO_INCREMENT PRIMARY KEY,
                    Username VARCHAR(50) NOT NULL,
                    Email VARCHAR(100) NOT NULL UNIQUE,
                    PasswordHash VARCHAR(255) NOT NULL,
                    RoleID INT NOT NULL,
                    IsActive BOOLEAN DEFAULT TRUE,
                    ProfileImage MEDIUMBLOB NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
                );",

                // 3. טבלת להקות (Bands) - שונתה לשמירת תמונה כ-BLOB
                @"CREATE TABLE IF NOT EXISTS Bands (
                    BandID INT AUTO_INCREMENT PRIMARY KEY,
                    BandName VARCHAR(100) NOT NULL,
                    Genre VARCHAR(50),
                    ImageData MEDIUMBLOB NULL
                );",

                // 4. טבלת נגנים (Musicians) - מקושרת ל-Bands
                @"CREATE TABLE IF NOT EXISTS Musicians (
                    MusicianID INT AUTO_INCREMENT PRIMARY KEY,
                    BandID INT NOT NULL,
                    FullName VARCHAR(100) NOT NULL,
                    RoleInBand VARCHAR(50),
                    ImageUrl VARCHAR(255),
                    FOREIGN KEY (BandID) REFERENCES Bands(BandID) ON DELETE CASCADE
                );",

                // 5. טבלת שירים (Songs) - מקושרת ל-Bands
                @"CREATE TABLE IF NOT EXISTS Songs (
                    SongID INT AUTO_INCREMENT PRIMARY KEY,
                    BandID INT NOT NULL,
                    SongName VARCHAR(100) NOT NULL,
                    ReleaseYear INT,
                    FullAudioUrl VARCHAR(255),
                    FOREIGN KEY (BandID) REFERENCES Bands(BandID) ON DELETE CASCADE
                );",

                // 6. טבלת כלי נגינה (Instruments)
                @"CREATE TABLE IF NOT EXISTS Instruments (
                    InstrumentID INT AUTO_INCREMENT PRIMARY KEY,
                    InstrumentName VARCHAR(50) NOT NULL
                );",

                // 7. טבלת שיעורים (SongLessons) - טבלת איחוד
                @"CREATE TABLE IF NOT EXISTS SongLessons (
                    LessonID INT AUTO_INCREMENT PRIMARY KEY,
                    SongID INT NOT NULL,
                    InstrumentID INT NOT NULL,
                    MusicianID INT NULL,
                    CreatedByUserID INT NOT NULL,
                    TabsDataJson LONGTEXT,
                    MinusAudioUrl VARCHAR(255),
                    Difficulty VARCHAR(20),
                    IsPublished BOOLEAN DEFAULT TRUE,
                    FOREIGN KEY (SongID) REFERENCES Songs(SongID) ON DELETE CASCADE,
                    FOREIGN KEY (InstrumentID) REFERENCES Instruments(InstrumentID),
                    FOREIGN KEY (MusicianID) REFERENCES Musicians(MusicianID),
                    FOREIGN KEY (CreatedByUserID) REFERENCES Users(UserID)
                );"
            };

            // הרצת כל שאילתה בנפרד
            foreach (var query in createTableQueries)
            {
                using var cmd = new MySqlCommand(query, conn);
                await cmd.ExecuteNonQueryAsync();
            }

            Console.WriteLine("[DB] All seven tables are ready");
        }

        // הוספת עמודת ProfileImage לטבלת Users קיימת (כי CREATE TABLE IF NOT EXISTS לא משנה טבלה שכבר נוצרה)
        private static async Task AddProfileImageColumnAsync(string dbConnectionString)
        {
            using var conn = new MySqlConnection(dbConnectionString);
            await conn.OpenAsync();

            string checkSql = @"
                SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'ProfileImage';";

            using var checkCmd = new MySqlCommand(checkSql, conn);
            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());
            if (count > 0)
            {
                return;
            }

            string alterSql = "ALTER TABLE Users ADD COLUMN ProfileImage MEDIUMBLOB NULL;";
            using var alterCmd = new MySqlCommand(alterSql, conn);
            await alterCmd.ExecuteNonQueryAsync();

            Console.WriteLine("[DB] Added column ProfileImage to Users");
        }

        // חדש: הוספת עמודת ImageData לטבלת Bands (והסרת עמודת ImageUrl הישנה אם קיימת)
        private static async Task AddBandImageColumnAsync(string dbConnectionString)
        {
            using var conn = new MySqlConnection(dbConnectionString);
            await conn.OpenAsync();

            string checkSql = @"
                SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Bands' AND COLUMN_NAME = 'ImageData';";

            using var checkCmd = new MySqlCommand(checkSql, conn);
            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());
            if (count > 0)
            {
                return; // העמודה כבר קיימת
            }

            // הוספת העמודה החדשה
            string alterAddSql = "ALTER TABLE Bands ADD COLUMN ImageData MEDIUMBLOB NULL;";
            using var alterAddCmd = new MySqlCommand(alterAddSql, conn);
            await alterAddCmd.ExecuteNonQueryAsync();

            // בדיקה אם קיימת העמודה הישנה "ImageUrl", ואם כן - הסרתה
            string checkUrlSql = @"
                SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Bands' AND COLUMN_NAME = 'ImageUrl';";
            using var checkUrlCmd = new MySqlCommand(checkUrlSql, conn);
            long hasUrlCount = Convert.ToInt64(await checkUrlCmd.ExecuteScalarAsync());

            if (hasUrlCount > 0)
            {
                string dropUrlSql = "ALTER TABLE Bands DROP COLUMN ImageUrl;";
                using var dropUrlCmd = new MySqlCommand(dropUrlSql, conn);
                await dropUrlCmd.ExecuteNonQueryAsync();
            }

            Console.WriteLine("[DB] Updated Bands table for BLOB images");
        }

        // הכנסת תפקידי ברירת מחדל
        private static async Task SeedRolesAsync(string connectionString)
        {
            using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Roles;";
            using var checkCmd = new MySqlCommand(checkSql, conn);
            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());

            if (count == 0)
            {
                string insertSql = "INSERT INTO Roles (RoleName) VALUES ('Guest'), ('Student'), ('Teacher'), ('Admin');";
                using var insertCmd = new MySqlCommand(insertSql, conn);
                await insertCmd.ExecuteNonQueryAsync();

                Console.WriteLine("[DB] Added the roles: Guest, Student, Teacher, Admin");
            }
            else
            {
                Console.WriteLine("[DB] Roles table already filled");
            }
        }

        // הכנסת משתמשי בדיקה ראשוניים עם סיסמאות מגובבות ב-BCrypt
        private static async Task SeedUsersAsync(string connectionString)
        {
            using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Users;";
            using var checkCmd = new MySqlCommand(checkSql, conn);
            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());

            if (count == 0)
            {
                var usersToSeed = new[]
                {
                    new { Username = "admin", Email = "admin@instrumental.com", PlainPassword = "admin", RoleId = 4 },
                    new { Username = "teacher", Email = "teacher@instrumental.com", PlainPassword = "teacher", RoleId = 3 },
                    new { Username = "user", Email = "user@instrumental.com", PlainPassword = "user", RoleId = 2 },
                    new { Username = "teacher1", Email = "teacher1@school.com", PlainPassword = "123456", RoleId = 3 },
                    new { Username = "teacher2", Email = "teacher2@school.com", PlainPassword = "123456", RoleId = 3 },
                    new { Username = "student1", Email = "student1@school.com", PlainPassword = "123456", RoleId = 2 },
                    new { Username = "student2", Email = "student2@school.com", PlainPassword = "123456", RoleId = 2 },
                    new { Username = "student3", Email = "student3@school.com", PlainPassword = "123456", RoleId = 2 },
                    new { Username = "student4", Email = "student4@school.com", PlainPassword = "123456", RoleId = 2 },
                    new { Username = "student5", Email = "student5@school.com", PlainPassword = "123456", RoleId = 2 }
                };

                string insertSql = @"
                    INSERT INTO Users (Username, Email, PasswordHash, RoleID, IsActive)
                    VALUES (@username, @email, @passwordHash, @roleId, TRUE);";

                foreach (var u in usersToSeed)
                {
                    using var cmd = new MySqlCommand(insertSql, conn);
                    cmd.Parameters.AddWithValue("@username", u.Username);
                    cmd.Parameters.AddWithValue("@email", u.Email);
                    cmd.Parameters.AddWithValue("@passwordHash", BCrypt.Net.BCrypt.HashPassword(u.PlainPassword));
                    cmd.Parameters.AddWithValue("@roleId", u.RoleId);
                    await cmd.ExecuteNonQueryAsync();
                }

                Console.WriteLine("[DB] Seed users added");
            }
            else
            {
                Console.WriteLine($"[DB] Users table already has {count} users, no seed users added");
            }
        }

        // הכנסת נתוני התחלה לקטלוג: כלי נגינה, להקות, שירים ונגנים
        private static async Task SeedCatalogAsync(string connectionString)
        {
            using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Bands;";
            using var checkCmd = new MySqlCommand(checkSql, conn);
            long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());

            if (count > 0)
            {
                Console.WriteLine("[DB] Catalog tables already filled");
                return;
            }

            // 1. כלי נגינה
            string insertInstruments = "INSERT INTO Instruments (InstrumentName) VALUES ('Electric Guitar'), ('Bass Guitar'), ('Drums'), ('Vocals'), ('Keyboard');";
            using var cmdInstruments = new MySqlCommand(insertInstruments, conn);
            await cmdInstruments.ExecuteNonQueryAsync();

            // 2. להקות - הוסרו ה-URL מה-INSERT כי העמודה שונתה ל-BLOB, נוסיף אותן ללא תמונה בהתחלה
            string insertBands = @"
                INSERT INTO Bands (BandName, Genre) VALUES 
                ('Metallica', 'Thrash Metal'),
                ('Iron Maiden', 'Heavy Metal'),
                ('Gojira', 'Progressive/Death Metal');";
            using var cmdBands = new MySqlCommand(insertBands, conn);
            await cmdBands.ExecuteNonQueryAsync();

            // 3. שירים
            string insertSongs = @"
                INSERT INTO Songs (BandID, SongName, ReleaseYear) VALUES 
                (1, 'Master of Puppets', 1986),
                (1, 'Enter Sandman', 1991),
                (2, 'The Trooper', 1983),
                (2, 'Fear of the Dark', 1992),
                (3, 'Stranded', 2016),
                (3, 'Silvera', 2016);";
            using var cmdSongs = new MySqlCommand(insertSongs, conn);
            await cmdSongs.ExecuteNonQueryAsync();

            // 4. נגנים מובילים
            string insertMusicians = @"
                INSERT INTO Musicians (BandID, FullName, RoleInBand) VALUES 
                (1, 'James Hetfield', 'Rhythm Guitar & Vocals'),
                (1, 'Kirk Hammett', 'Lead Guitar'),
                (2, 'Bruce Dickinson', 'Vocals'),
                (2, 'Steve Harris', 'Bass'),
                (3, 'Joe Duplantier', 'Rhythm Guitar & Vocals');";
            using var cmdMusicians = new MySqlCommand(insertMusicians, conn);
            await cmdMusicians.ExecuteNonQueryAsync();

            Console.WriteLine("[DB] Catalog seed data (Bands, Songs, Instruments, Musicians) added successfully");
        }
    }
}