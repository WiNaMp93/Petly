import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Appointment, AuthResponse, ChatMessage, ChatResponse, Dashboard, MedicalRecord,
  Pet, TimeBlock, Treatment, TreatmentType, User, Vet, WorkingHours,
} from '../models';

// שירות אחד שמרכז את כל הקריאות לשרת (REST API).
// כל פונקציה מחזירה Observable - "הבטחה" לתשובה שתגיע; המסך נרשם אליה עם subscribe.
// הכתובות מתחילות ב-/api, ושרת הפיתוח של Angular מעביר אותן לשרת ה-.NET (ראו proxy.conf.json).
@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private base = '/api';

  // ----- התחברות ומשתמשים -----
  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.base}/auth/login`, { email, password });
  }
  register(data: { fullName: string; email: string; password: string; phone?: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.base}/auth/register`, data);
  }
  updateMe(data: { fullName: string; phone?: string; address?: string }): Observable<User> {
    return this.http.put<User>(`${this.base}/users/me`, data);
  }
  getUsers(): Observable<User[]> {
    return this.http.get<User[]>(`${this.base}/users`);
  }
  setUserActive(userId: number, isActive: boolean): Observable<void> {
    return this.http.put<void>(`${this.base}/users/${userId}/active`, { isActive });
  }
  changeUserRole(userId: number, role: string): Observable<void> {
    return this.http.put<void>(`${this.base}/users/${userId}/role`, { role });
  }

  // ----- חיות מחמד -----
  getPets(search = ''): Observable<Pet[]> {
    return this.http.get<Pet[]>(`${this.base}/pets`, { params: { search } });
  }
  getPet(id: number): Observable<Pet> {
    return this.http.get<Pet>(`${this.base}/pets/${id}`);
  }
  addPet(pet: Partial<Pet>): Observable<Pet> {
    return this.http.post<Pet>(`${this.base}/pets`, pet);
  }
  updatePet(id: number, pet: Partial<Pet>): Observable<Pet> {
    return this.http.put<Pet>(`${this.base}/pets/${id}`, pet);
  }
  deletePet(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/pets/${id}`);
  }

  // ----- תיק רפואי -----
  getRecords(petId: number): Observable<MedicalRecord[]> {
    return this.http.get<MedicalRecord[]>(`${this.base}/pets/${petId}/records`);
  }
  addRecord(petId: number, record: Partial<MedicalRecord>): Observable<MedicalRecord> {
    return this.http.post<MedicalRecord>(`${this.base}/pets/${petId}/records`, record);
  }
  updateRecord(recordId: number, record: Partial<MedicalRecord>): Observable<MedicalRecord> {
    return this.http.put<MedicalRecord>(`${this.base}/pets/records/${recordId}`, record);
  }
  getTreatments(petId: number): Observable<Treatment[]> {
    return this.http.get<Treatment[]>(`${this.base}/pets/${petId}/treatments`);
  }
  addTreatment(petId: number, treatment: Partial<Treatment>): Observable<Treatment> {
    return this.http.post<Treatment>(`${this.base}/pets/${petId}/treatments`, treatment);
  }
  updateTreatment(treatmentId: number, treatment: Partial<Treatment>): Observable<Treatment> {
    return this.http.put<Treatment>(`${this.base}/pets/treatments/${treatmentId}`, treatment);
  }
  getUpcomingTreatments(): Observable<Treatment[]> {
    return this.http.get<Treatment[]>(`${this.base}/pets/treatments/upcoming`);
  }

  // ----- וטרינרים -----
  getVets(): Observable<Vet[]> {
    return this.http.get<Vet[]>(`${this.base}/vets`);
  }
  getMyVet(): Observable<Vet> {
    return this.http.get<Vet>(`${this.base}/vets/me`);
  }
  createVet(data: Partial<Vet> & { password: string }): Observable<Vet> {
    return this.http.post<Vet>(`${this.base}/vets`, data);
  }
  updateVet(id: number, data: Partial<Vet>): Observable<Vet> {
    return this.http.put<Vet>(`${this.base}/vets/${id}`, data);
  }
  getWorkingHours(vetId: number): Observable<WorkingHours[]> {
    return this.http.get<WorkingHours[]>(`${this.base}/vets/${vetId}/working-hours`);
  }
  setWorkingHours(vetId: number, hours: WorkingHours[]): Observable<void> {
    return this.http.put<void>(`${this.base}/vets/${vetId}/working-hours`, hours);
  }
  getBlocks(vetId: number): Observable<TimeBlock[]> {
    return this.http.get<TimeBlock[]>(`${this.base}/vets/${vetId}/blocks`);
  }
  addBlock(vetId: number, block: { start: string; end: string; reason?: string }): Observable<TimeBlock> {
    return this.http.post<TimeBlock>(`${this.base}/vets/${vetId}/blocks`, block);
  }
  deleteBlock(blockId: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/vets/blocks/${blockId}`);
  }

  // ----- תורים -----
  getTreatmentTypes(): Observable<TreatmentType[]> {
    return this.http.get<TreatmentType[]>(`${this.base}/appointments/treatment-types`);
  }
  getAvailableSlots(vetId: number, date: string, treatmentTypeId: number): Observable<string[]> {
    return this.http.get<string[]>(`${this.base}/appointments/available`, { params: { vetId, date, treatmentTypeId } });
  }
  getAppointments(filters: { date?: string; status?: string; vetId?: number } = {}): Observable<Appointment[]> {
    // שולחים לשרת רק את המסננים שבאמת מולאו
    const params: Record<string, string | number> = {};
    if (filters.date) params['date'] = filters.date;
    if (filters.status) params['status'] = filters.status;
    if (filters.vetId) params['vetId'] = filters.vetId;
    return this.http.get<Appointment[]>(`${this.base}/appointments`, { params });
  }
  bookAppointment(data: { petId: number; vetId: number; treatmentTypeId: number; start: string; notes?: string }): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments`, data);
  }
  rescheduleAppointment(id: number, start: string): Observable<Appointment> {
    return this.http.put<Appointment>(`${this.base}/appointments/${id}/reschedule`, { start });
  }
  cancelAppointment(id: number): Observable<void> {
    return this.http.put<void>(`${this.base}/appointments/${id}/cancel`, {});
  }
  completeAppointment(id: number): Observable<void> {
    return this.http.put<void>(`${this.base}/appointments/${id}/complete`, {});
  }

  // ----- צ'אטבוט -----
  sendChat(messages: ChatMessage[]): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(`${this.base}/chat`, { messages });
  }

  // ----- דוחות וגיבוי -----
  getDashboard(): Observable<Dashboard> {
    return this.http.get<Dashboard>(`${this.base}/reports/dashboard`);
  }
  backupNow(): Observable<{ fileName: string }> {
    return this.http.post<{ fileName: string }>(`${this.base}/backup`, {});
  }
}
