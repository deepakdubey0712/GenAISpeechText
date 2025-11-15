import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class SpeechTranscriptionService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) {}

  transcribeAudio(audioFile: File): Observable<any> {
    const formData = new FormData();
    formData.append('audioFile', audioFile);
    return this.http.post(`${this.apiUrl}/transcribe`, formData);
  }
}