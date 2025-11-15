namespace SpeechToTextApi.Models
{
    public class TranscriptionResult
    {
        public string Text { get; set; } = string.Empty;
        public long OffsetInTicks { get; set; }
        public long DurationInTicks { get; set; }
        public double Confidence { get; set; }
        public List<WordTiming> Words { get; set; } = new();
    }

    public class WordTiming
    {
        public string Word { get; set; } = string.Empty;
        public long Offset { get; set; }
        public long Duration { get; set; }
    }
}