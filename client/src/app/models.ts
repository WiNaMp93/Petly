// הטיפוסים (interfaces) של הנתונים שעוברים בין הלקוח לשרת.
// הם תואמים ל-DTOs שהוגדרו בצד השרת (Petly.BLL/Dtos.cs).

export type Role = 'Owner' | 'Vet' | 'Admin';   // שלושת התפקידים במערכת

export interface User {
  id: number;
  fullName: string;
  email: string;
  phone?: string;
  address?: string;
  role: Role;
  isActive: boolean;
}

export interface AuthResponse {   // התשובה להתחברות: טוקן + פרטי המשתמש
  token: string;
  user: User;
}

export interface Pet {
  id: number;
  ownerId: number;
  ownerName: string;
  ownerPhone?: string;
  name: string;
  species: string;
  breed?: string;
  gender?: string;
  birthDate?: string;     // תאריכים מגיעים מהשרת כטקסט
  weightKg?: number;
  allergies?: string;
  imageData?: string;     // התמונה כ-data URL
}

export interface Vet {
  id: number;
  userId: number;
  fullName: string;
  email: string;
  phone?: string;
  specialty?: string;
  licenseNumber?: string;
  isActive: boolean;
}

export interface WorkingHours {
  dayOfWeek: number;   // 0 = ראשון ... 6 = שבת
  startTime: string;   // "09:00"
  endTime: string;     // "17:00"
}

export interface TimeBlock {
  id: number;
  start: string;
  end: string;
  reason?: string;
}

export interface TreatmentType {
  id: number;
  name: string;
  durationMinutes: number;
}

export interface Appointment {
  id: number;
  petId: number;
  petName: string;
  ownerName: string;
  ownerPhone?: string;
  vetId: number;
  vetName: string;
  treatmentTypeId: number;
  treatmentName: string;
  start: string;
  end: string;
  status: 'Scheduled' | 'Cancelled' | 'Completed';
  notes?: string;
}

export interface MedicalRecord {
  id: number;
  petId: number;
  vetName: string;
  visitDate: string;
  diagnosis: string;
  notes?: string;
}

export interface Treatment {
  id: number;
  petId: number;
  petName: string;
  ownerName: string;
  vetName: string;
  kind: 'Vaccine' | 'Treatment';
  name: string;
  datePerformed: string;
  nextDueDate?: string;
  notes?: string;
}

export interface ChatMessage {
  role: 'user' | 'assistant';   // מי כתב: המשתמש או הבוט
  content: string;
}

export interface ChatResponse {
  reply: string;
  isEmergency: boolean;
}

export interface NameCount {   // שם + כמות, לציור גרפים
  name: string;
  count: number;
}

export interface Dashboard {
  appointmentsToday: number;
  registeredPets: number;
  totalAppointments: number;
  cancelledAppointments: number;
  cancellationRate: number;
  upcomingTreatments: number;
  appointmentsByVet: NameCount[];
  treatmentTypeDistribution: NameCount[];
}
