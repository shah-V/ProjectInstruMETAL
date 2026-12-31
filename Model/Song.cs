namespace Model
{
    public class Song
    {
        public int Id { get; set; }
        public int BandId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? ReleaseYear { get; set; }
        public string? FullAudioUrl { get; set; }

        // מאפיין עזר לתצוגה (לא נשמר ישירות בטבלת השירים, יאוכלס בעזרת JOIN)
        public string BandName { get; set; } = string.Empty;
    }
}