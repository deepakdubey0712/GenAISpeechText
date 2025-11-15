import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SpeechTranscriptionService } from './speech-transcription.service';

@Component({
  selector: 'app-speech-transcription',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="transcription-container">
      <h1>Speech to Text Transcription</h1>

      <!-- File Upload -->
      <div class="upload-section">
        <h2>Upload Audio File</h2>
        <input type="file" (change)="onFileSelected($event)" accept="audio/*" />
        <button (click)="uploadAndTranscribe()" [disabled]="!selectedFile || isProcessing">
          {{ isProcessing ? 'Processing...' : 'Upload & Transcribe' }}
        </button>
      </div>

      <!-- Live Recording -->
      <div class="recording-section">
        <h2>Live Audio Recording</h2>
        <button (click)="toggleRecording()" [class.recording]="isRecording" [disabled]="isProcessing">
          {{ isRecording ? 'Stop Recording' : 'Start Recording' }}
        </button>
        @if (isRecording) {
        <div class="recording-status">🎤 Recording in progress...</div>
        }
        @if (isProcessing && !isRecording) {
        <div class="processing-status">
          <div class="spinner"></div>
          ⏳ Processing your recording...
        </div>
        }
      </div>

      <!-- Live Transcription Results -->
      @if (isRecording || isProcessing || transcriptionText) {
      <div class="results-section">
        <h2>{{ isRecording ? 'Live Transcription' : (isProcessing ? 'Processing...' : 'Transcription Result') }}</h2>
        <div class="transcription-output" [class.live-output]="isRecording">
          @if (isRecording) {
            <div class="live-indicator">🎤 Listening...</div>
            <div class="transcription-text">Speak now...</div>
          } @else if (isProcessing) {
            <div class="processing-indicator">⏳ Processing your recording...</div>
          } @else {
            <div class="transcription-text">{{ transcriptionText }}</div>
            @if (transcriptionText) {
              <div class="transcription-meta">
                <small>Transcription completed • {{ transcriptionText.split(' ').length }} words</small>
                <button class="copy-btn" (click)="copyToClipboard()" title="Copy to clipboard">
                  📋 Copy
                </button>
              </div>
            }
          }
        </div>
      </div>
      }
      


      <!-- Error Display -->
      @if (errorMessage) {
      <div class="error-message">{{ errorMessage }}</div>
      }
    </div>
  `,
  styles: [
    `
      .transcription-container {
        max-width: 800px;
        margin: 0 auto;
        padding: 20px;
        font-family: Arial, sans-serif;
      }
      h1 {
        text-align: center;
        color: #333;
        margin-bottom: 30px;
      }
      .upload-section,
      .recording-section {
        background: #f5f5f5;
        padding: 20px;
        margin: 20px 0;
        border-radius: 8px;
      }
      h2 {
        margin-top: 0;
        color: #555;
      }
      input[type='file'] {
        margin: 10px 0;
        padding: 8px;
        width: 100%;
      }
      button {
        background: #007bff;
        color: white;
        border: none;
        padding: 12px 24px;
        border-radius: 4px;
        cursor: pointer;
        margin: 10px 0;
      }
      button:hover {
        background: #0056b3;
      }
      button:disabled {
        background: #ccc;
        cursor: not-allowed;
      }
      button.recording {
        background: #dc3545;
      }
      .recording-status {
        color: #dc3545;
        font-weight: bold;
        animation: blink 1s infinite;
      }
      .processing-status {
        color: #007bff;
        font-weight: bold;
        display: flex;
        align-items: center;
        gap: 10px;
      }
      .spinner {
        width: 20px;
        height: 20px;
        border: 2px solid #f3f3f3;
        border-top: 2px solid #007bff;
        border-radius: 50%;
        animation: spin 1s linear infinite;
      }
      @keyframes spin {
        0% { transform: rotate(0deg); }
        100% { transform: rotate(360deg); }
      }
      @keyframes blink {
        0%,
        50% {
          opacity: 1;
        }
        51%,
        100% {
          opacity: 0.5;
        }
      }
      @keyframes pulse {
        0% {
          opacity: 1;
        }
        50% {
          opacity: 0.6;
        }
        100% {
          opacity: 1;
        }
      }
      .results-section {
        background: #e8f5e8;
        padding: 20px;
        margin: 20px 0;
        border-radius: 8px;
      }
      .transcription-output {
        background: white;
        padding: 15px;
        border-radius: 4px;
        min-height: 100px;
        white-space: pre-wrap;
        border: 2px solid #e0e0e0;
        transition: all 0.3s ease;
      }
      .transcription-output.live-output {
        border-color: #dc3545;
        box-shadow: 0 0 10px rgba(220, 53, 69, 0.2);
      }
      .live-indicator {
        color: #dc3545;
        font-weight: bold;
        margin-bottom: 10px;
        animation: pulse 1.5s infinite;
      }
      .processing-indicator {
        color: #007bff;
        font-weight: bold;
        text-align: center;
        animation: pulse 1.5s infinite;
      }
      .transcription-text {
        font-size: 16px;
        line-height: 1.5;
        color: #333;
      }
      .transcription-meta {
        margin-top: 10px;
        padding-top: 10px;
        border-top: 1px solid #eee;
        color: #666;
        display: flex;
        justify-content: space-between;
        align-items: center;
      }
      .copy-btn {
        background: #28a745;
        color: white;
        border: none;
        padding: 6px 12px;
        border-radius: 4px;
        cursor: pointer;
        font-size: 12px;
        margin: 0;
      }
      .copy-btn:hover {
        background: #218838;
      }
      .error-message {
        background: #f8d7da;
        color: #721c24;
        padding: 12px;
        border-radius: 4px;
        margin: 10px 0;
      }
    `,
  ],
  providers: [SpeechTranscriptionService],
})
export class SpeechTranscriptionComponent {
  selectedFile: File | null = null;
  isProcessing = false;
  isRecording = false;
  transcriptionText = '';
  errorMessage = '';

  private mediaRecorder: MediaRecorder | null = null;
  private audioChunks: Blob[] = [];

  constructor(private speechTranscriptionService: SpeechTranscriptionService, private cdr: ChangeDetectorRef) {}

  onFileSelected(event: any) {
    this.selectedFile = event.target.files[0];
    this.clearMessages();
  }

  uploadAndTranscribe() {
    if (!this.selectedFile) return;

    this.isProcessing = true;
    this.clearMessages();

    this.speechTranscriptionService.transcribeAudio(this.selectedFile).subscribe({
      next: (response) => {
        this.transcriptionText = this.decodeHtmlEntities(response.text);
        this.isProcessing = false;
      },
      error: (err) => {
        this.errorMessage = 'Transcription failed: ' + err.message;
        this.isProcessing = false;
      },
    });
  }

  async toggleRecording() {
    if (this.isRecording) {
      this.stopRecording();
    } else {
      await this.startRecording();
    }
  }

  private async startRecording() {
    try {
      this.clearMessages();
      
      const stream = await navigator.mediaDevices.getUserMedia({ 
        audio: { 
          sampleRate: 16000,
          channelCount: 1,
          sampleSize: 16
        } 
      });
      
      let options: MediaRecorderOptions = {};
      if (MediaRecorder.isTypeSupported('audio/wav')) {
        options = { mimeType: 'audio/wav' };
      }
      
      this.mediaRecorder = new MediaRecorder(stream, options);
      this.audioChunks = [];

      this.mediaRecorder.ondataavailable = (event) => this.audioChunks.push(event.data);
      this.mediaRecorder.onstop = () => this.processRecording();

      this.mediaRecorder.start();
      this.isRecording = true;
      this.cdr.detectChanges(); // Force UI update
    } catch (err) {
      this.errorMessage = 'Microphone access denied';
    }
  }

  private stopRecording() {
    console.log('stopRecording called');
    if (this.mediaRecorder) {
      this.mediaRecorder.stop();
      this.mediaRecorder.stream.getTracks().forEach((track) => track.stop());
      this.isRecording = false;
      this.cdr.detectChanges(); // Force UI update
      console.log('Recording stopped, isRecording:', this.isRecording);
    }
  }

  private processRecording() {
    console.log('processRecording called');
    const mimeType = this.mediaRecorder?.mimeType || 'audio/webm';
    let extension = '.webm';
    if (mimeType.includes('wav')) extension = '.wav';
    else if (mimeType.includes('webm')) extension = '.webm';
    
    const audioBlob = new Blob(this.audioChunks, { type: mimeType });
    const recordedFile = new File([audioBlob], `live-recording${extension}`, { type: mimeType });

    console.log('Setting isProcessing to true');
    this.isProcessing = true;
    
    this.speechTranscriptionService.transcribeAudio(recordedFile).subscribe({
      next: (response) => {
        console.log('API Response received:', response);
        const decodedText = this.decodeHtmlEntities(response.text || 'No speech detected');
        console.log('Decoded text:', decodedText);
        this.transcriptionText = decodedText;
        this.isProcessing = false;
        this.cdr.detectChanges(); // Force UI update
        console.log('UI State - isProcessing:', this.isProcessing, 'transcriptionText:', this.transcriptionText);
      },
      error: (err) => {
        console.error('API Error:', err);
        this.errorMessage = 'Recording transcription failed: ' + err.message;
        this.isProcessing = false;
      },
    });
  }

  private clearMessages() {
    this.errorMessage = '';
    this.transcriptionText = '';
  }

  copyToClipboard() {
    if (this.transcriptionText) {
      navigator.clipboard.writeText(this.transcriptionText).then(() => {
        // Show temporary success message
        const originalText = this.transcriptionText;
        this.transcriptionText = 'Copied to clipboard! ✓';
        setTimeout(() => {
          this.transcriptionText = originalText;
        }, 1000);
      }).catch(() => {
        this.errorMessage = 'Failed to copy to clipboard';
      });
    }
  }

  private decodeHtmlEntities(text: string): string {
    const textarea = document.createElement('textarea');
    textarea.innerHTML = text;
    return textarea.value;
  }


}
