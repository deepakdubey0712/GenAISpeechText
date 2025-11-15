using Microsoft.AspNetCore.Mvc;
using SpeechToTextApi.Services;
using SpeechToTextApi.Interfaces;
using SpeechToTextApi;
using SpeechToTextApi.Models;
using System.IO;

namespace SpeechToTextApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SpeechController : ControllerBase
    {
        private readonly SpeechService _speechService;
        private readonly ITranscriptionRepository _repo;
        private readonly ILogger<SpeechController> _logger;

        public SpeechController(SpeechService speechService, ITranscriptionRepository repo, ILogger<SpeechController> logger)
        {
            _speechService = speechService;
            _repo = repo;
            _logger = logger;
        }

        [HttpPost("transcribe")]
        public async Task<IActionResult> Transcribe(IFormFile audioFile)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return BadRequest("No audio file provided.");
            }

            _logger.LogInformation($"Processing: {audioFile.FileName} ({audioFile.Length} bytes)");

            // Save uploaded file temporarily for FFMpeg processing
            var tempInput = Path.GetTempFileName() + Path.GetExtension(audioFile.FileName);
            
            try
            {
                using (var fileStream = new FileStream(tempInput, FileMode.Create))
                {
                    await audioFile.CopyToAsync(fileStream);
                }
                
                using var stream = new FileStream(tempInput, FileMode.Open);
                var text = await _speechService.TranscribeAsync(stream);
                
                _logger.LogInformation($"Transcribed text: '{text}'");
                
                var transcription = await _repo.AddAsync(new Transcription { Text = text });
                _logger.LogInformation($"Transcription completed: ID {transcription.Id}");
                
                return Ok(new { text = transcription.Text, id = transcription.Id });
            }
            finally
            {
                // Clean up temporary input file
                if (System.IO.File.Exists(tempInput)) System.IO.File.Delete(tempInput);
            }
        }


    }
}