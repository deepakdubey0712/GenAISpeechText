using Microsoft.EntityFrameworkCore;

namespace SpeechToTextApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Transcription> Transcriptions { get; set; }
    
    }
}