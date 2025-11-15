using System.Collections.Generic;
using System.Threading.Tasks;

namespace SpeechToTextApi.Interfaces
{


    public interface ITranscriptionRepository
    {
        Task<IEnumerable<Transcription>> GetAllAsync();
        Task<Transcription> AddAsync(Transcription transcription);
    }
}