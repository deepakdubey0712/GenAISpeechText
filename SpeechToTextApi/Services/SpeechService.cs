using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using SpeechToTextApi.Models;
using System.Diagnostics;
using FFMpegCore;

namespace SpeechToTextApi.Services
{
    /// <summary>
    /// Service for converting audio files to text using Azure Speech Service
    /// Supports multiple audio formats (WAV, WebM) with automatic conversion
    /// </summary>
    public class SpeechService
    {
        private readonly string _key;    // Azure Speech Service subscription key
        private readonly string _region; // Azure region (e.g., "eastus")
        private readonly ILogger<SpeechService> _logger;

        public SpeechService(string key, string region, ILogger<SpeechService> logger)
        {
            _key = key;
            _region = region;
            _logger = logger;
        }

        /// <summary>
        /// Simple transcription - returns only the text result
        /// </summary>
        public async Task<string> TranscribeAsync(Stream audioStream)
        {
            var result = await TranscribeWithTimingAsync(audioStream);
            return result.Text;
        }

        /// <summary>
        /// Main transcription method with detailed timing information
        /// Process: Stream → Bytes → WAV File → Azure Speech → Result
        /// </summary>
        public async Task<TranscriptionResult> TranscribeWithTimingAsync(Stream audioStream)
        {
            _logger.LogInformation("Starting detailed transcription with timing");
            
            // Step 1: Convert stream to byte array
            var buffer = await PrepareAudioDataAsync(audioStream);
            
            // Step 2: Detect format and convert to WAV if needed
            var wavFile = await PrepareWavFileAsync(buffer);
            
            try
            {
                // Step 3: Process with Azure Speech Service
                return await ProcessAudioWithAzureAsync(wavFile);
            }
            finally
            {
                // Step 4: Clean up temporary files
                if (File.Exists(wavFile)) File.Delete(wavFile);
            }
        }

        /// <summary>
        /// Converts audio stream to byte array for processing
        /// Validates that audio data is present
        /// </summary>
        private async Task<byte[]> PrepareAudioDataAsync(Stream audioStream)
        {
            using var memoryStream = new MemoryStream();
            await audioStream.CopyToAsync(memoryStream);
            
            if (memoryStream.Length == 0)
                throw new ArgumentException("No audio data received");
                
            return memoryStream.ToArray();
        }

        /// <summary>
        /// Detects audio format and ensures we have a WAV file for Azure Speech Service
        /// If not WAV, converts using FFmpeg. Azure Speech works best with WAV format.
        /// </summary>
        private async Task<string> PrepareWavFileAsync(byte[] buffer)
        {
            // Detect format by examining file headers
            var audioFormat = DetectAudioFormat(buffer);
            _logger.LogInformation($"Detected audio format: {audioFormat}");
            
            // Save to temporary file with correct extension
            var tempFile = Path.GetTempFileName() + GetFileExtension(audioFormat);
            await File.WriteAllBytesAsync(tempFile, buffer);
            
            // Return WAV file directly, or convert other formats to WAV
            return audioFormat == "WAV" ? tempFile : await ConvertToWavAsync(tempFile);
        }

        /// <summary>
        /// Processes WAV file with Azure Speech Service
        /// Configured for English (US) with word-level timestamps
        /// </summary>
        private async Task<TranscriptionResult> ProcessAudioWithAzureAsync(string wavFile)
        {
            // Configure Azure Speech Service
            var config = SpeechConfig.FromSubscription(_key, _region);
            config.SpeechRecognitionLanguage = "en-US";  // Set language
            config.RequestWordLevelTimestamps();          // Get timing for each word
            
            // Create recognizer with WAV file input
            using var audioConfig = AudioConfig.FromWavFileInput(wavFile);
            using var recognizer = new SpeechRecognizer(config, audioConfig);
            
            // Perform recognition
            var result = await recognizer.RecognizeOnceAsync();
            
            // Handle different result types
            return result.Reason switch
            {
                ResultReason.RecognizedSpeech => CreateTranscriptionResult(result),
                ResultReason.Canceled => throw new InvalidOperationException($"Recognition failed: {CancellationDetails.FromResult(result).ErrorDetails}"),
                _ => new TranscriptionResult { Text = "No speech recognized" }
            };
        }

        /// <summary>
        /// Creates detailed transcription result with text, timing, and confidence scores
        /// Includes word-level timing information if available
        /// </summary>
        private static TranscriptionResult CreateTranscriptionResult(SpeechRecognitionResult result)
        {
            var transcriptionResult = new TranscriptionResult
            {
                Text = result.Text,
                OffsetInTicks = result.OffsetInTicks,
                DurationInTicks = result.Duration.Ticks
            };
            
            // Add detailed word-level information if available
            var detailedResults = result.Best();
            if (detailedResults?.Any() == true)
            {
                var bestResult = detailedResults.First();
                transcriptionResult.Confidence = bestResult.Confidence;
                transcriptionResult.Words = bestResult.Words.Select(w => new WordTiming
                {
                    Word = w.Word,
                    Offset = w.Offset,
                    Duration = w.Duration
                }).ToList();
            }
            
            return transcriptionResult;
        }

        /// <summary>
        /// Detects audio format by examining file headers (magic bytes)
        /// WAV: Starts with "RIFF" and contains "WAVE"
        /// WebM: Starts with specific byte sequence (0x1A, 0x45, 0xDF, 0xA3)
        /// </summary>
        private string DetectAudioFormat(byte[] audioData)
        {
            if (audioData.Length < 12) return "UNKNOWN";
            
            // Check for WAV format (RIFF header)
            var header = System.Text.Encoding.ASCII.GetString(audioData, 0, 4);
            if (header == "RIFF")
            {
                var format = System.Text.Encoding.ASCII.GetString(audioData, 8, 4);
                if (format == "WAVE") return "WAV";
            }
            
            // Check for WebM format (EBML header)
            if (audioData.Length > 4 && audioData[0] == 0x1A && audioData[1] == 0x45 && audioData[2] == 0xDF && audioData[3] == 0xA3)
                return "WEBM";
            
            return "OTHER";
        }
        
        /// <summary>
        /// Maps audio format names to appropriate file extensions
        /// </summary>
        private string GetFileExtension(string format)
        {
            return format switch
            {
                "WAV" => ".wav",
                "WEBM" => ".webm",
                _ => ".audio"
            };
        }

        /// <summary>
        /// Converts any audio format to WAV using FFMpegCore
        /// Azure Speech SDK requires PCM WAV (16-bit, mono, 16kHz)
        /// </summary>
        private async Task<string> ConvertToWavAsync(string inputFile)
        {
            var outputFile = Path.ChangeExtension(Path.GetTempFileName(), ".wav");
            
            try
            {
                // Set FFmpeg executable path
                FFMpegCore.GlobalFFOptions.Configure(new FFMpegCore.FFOptions
                {
                    BinaryFolder = @"C:\Users\ddubey2\AppData\Local\Microsoft\WinGet\Links"
                });
                
                await FFMpegArguments
                    .FromFileInput(inputFile)
                    .OutputToFile(outputFile, true, options => options
                        .WithAudioCodec("pcm_s16le")  // PCM 16-bit
                        .WithAudioSamplingRate(16000) // 16kHz
                        .WithCustomArgument("-ac 1")) // Mono
                    .ProcessAsynchronously();
                
                // Clean up input file
                if (File.Exists(inputFile)) File.Delete(inputFile);
                
                return outputFile;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Audio conversion failed: {ex.Message}");
                throw new InvalidOperationException($"Failed to convert audio to WAV: {ex.Message}", ex);
            }
        }
    }
}