using Model;
using MySql.Data.MySqlClient;
using System.Data;

namespace DAL
{
    public class CatalogDB
    {
        private readonly string _connectionString;

        public CatalogDB(string connectionString)
        {
            _connectionString = connectionString;
        }

        // שליפת כל הלהקות (תוקן לשליפת ImageData במקום ImageUrl)
        public async Task<List<Band>> GetAllBandsAsync()
        {
            var bands = new List<Band>();
            using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync();

            string sql = "SELECT BandID, BandName, Genre, ImageData FROM Bands;";
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var band = new Band
                {
                    Id = reader.GetInt32("BandID"),
                    Name = reader.GetString("BandName"),
                    Genre = reader.IsDBNull(reader.GetOrdinal("Genre")) ? null : reader.GetString("Genre")
                };

                // קריאת התמונה הבינארית אם קיימת
                int imageOrdinal = reader.GetOrdinal("ImageData");
                if (!reader.IsDBNull(imageOrdinal))
                {
                    band.ImageData = (byte[])reader.GetValue(imageOrdinal);
                }

                bands.Add(band);
            }
            return bands;
        }

        // הפעולה החדשה - הוספת להקה עם תמונה כ-BLOB
        public async Task<bool> AddBandAsync(Band newBand)
        {
            string query = "INSERT INTO Bands (BandName, Genre, ImageData) VALUES (@Name, @Genre, @ImageData)";

            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", newBand.Name);
                    cmd.Parameters.AddWithValue("@Genre", newBand.Genre);

                    // טיפול בתמונה - אם הועלתה תמונה נשמור אותה, אחרת נשמור NULL
                    if (newBand.ImageData != null && newBand.ImageData.Length > 0)
                    {
                        cmd.Parameters.AddWithValue("@ImageData", newBand.ImageData);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@ImageData", DBNull.Value);
                    }

                    await conn.OpenAsync();
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        // שליפת כל השירים (ללא שינוי)
        public async Task<List<Song>> GetAllSongsAsync()
        {
            var songs = new List<Song>();
            using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync();

            string sql = @"
                SELECT s.SongID, s.BandID, s.SongName, s.ReleaseYear, s.FullAudioUrl, b.BandName 
                FROM Songs s
                JOIN Bands b ON s.BandID = b.BandID;";

            using var cmd = new MySqlCommand(sql, conn);
            using var reader = (MySqlDataReader)await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                songs.Add(new Song
                {
                    Id = reader.GetInt32("SongID"),
                    BandId = reader.GetInt32("BandID"),
                    Name = reader.GetString("SongName"),
                    ReleaseYear = reader.IsDBNull(reader.GetOrdinal("ReleaseYear")) ? null : reader.GetInt32("ReleaseYear"),
                    FullAudioUrl = reader.IsDBNull(reader.GetOrdinal("FullAudioUrl")) ? null : reader.GetString("FullAudioUrl"),
                    BandName = reader.GetString("BandName")
                });
            }
            return songs;
        }
        public async Task<List<Band>> GetBandsAsync(string searchQuery = "", string genre = "")
        {
            var bands = new List<Band>();
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            // בניית שאילתה דינמית לפי מה שהמשתמש הזין
            string query = "SELECT * FROM Bands WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(searchQuery)) query += " AND Name LIKE @search";
            if (!string.IsNullOrWhiteSpace(genre)) query += " AND Genre = @genre";

            using var command = new MySqlCommand(query, connection);

            // שימוש בפרמטרים להגנה מ-SQL Injection
            if (!string.IsNullOrWhiteSpace(searchQuery)) command.Parameters.AddWithValue("@search", "%" + searchQuery + "%");
            if (!string.IsNullOrWhiteSpace(genre)) command.Parameters.AddWithValue("@genre", genre);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                bands.Add(new Band
                {
                    Id = reader.GetInt32("Id"),
                    Name = reader.GetString("Name"),
                    Genre = reader.GetString("Genre"),
                    ImageData = reader["ImageData"] as byte[]
                });
            }
            return bands;
        }

        public async Task<List<string>> GetGenresAsync()
        {
            var genres = new List<string>();
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            // שאילתה נוספת שמביאה רק את הז'אנרים הייחודיים
            string query = "SELECT DISTINCT Genre FROM Bands WHERE Genre IS NOT NULL";
            using var command = new MySqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                genres.Add(reader.GetString(0));
            }
            return genres;
        }
    }
}