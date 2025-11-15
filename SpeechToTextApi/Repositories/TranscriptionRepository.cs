using Microsoft.EntityFrameworkCore;
using SpeechToTextApi.Data;
using SpeechToTextApi.Interfaces;


namespace SpeechToTextApi.Repositories
{
    public class TranscriptionRepository : ITranscriptionRepository
    {
        private readonly AppDbContext _context;
        public TranscriptionRepository(AppDbContext context) => _context = context;

        public async Task<IEnumerable<Transcription>> GetAllAsync() =>
            await _context.Transcriptions.ToListAsync();

        public async Task<Transcription> AddAsync(Transcription transcription)
        {
            _context.Transcriptions.Add(transcription);
            await _context.SaveChangesAsync();
            return transcription;
        }
    }

}