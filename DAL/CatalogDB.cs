using MySql.Data.MySqlClient;
using Model;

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
    }
}