import { Component } from '@angular/core';
import { SpeechTranscriptionComponent } from './speech-transcription/speech-transcription.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [SpeechTranscriptionComponent],
  template: '<app-speech-transcription></app-speech-transcription>'
})
export class AppComponent {}