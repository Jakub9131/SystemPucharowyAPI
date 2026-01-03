namespace SystemPucharowyAPI.Models
{
    public class Tournament
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public string Status { get; set; } = "Created"; 

        
        public Bracket? Bracket { get; set; }

        
        public List<User> Participants { get; set; } = new();
    }
}