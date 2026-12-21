import { Routes } from '@angular/router';
import { homeRedirectGuard, roleGuard } from './core/guards';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { MyPets } from './pages/my-pets/my-pets';
import { PetList } from './pages/pet-list/pet-list';
import { PetForm } from './pages/pet-form/pet-form';
import { PetProfile } from './pages/pet-profile/pet-profile';
import { BookAppointment } from './pages/book-appointment/book-appointment';
import { Appointments } from './pages/appointments/appointments';
import { Chat } from './pages/chat/chat';
import { Profile } from './pages/profile/profile';
import { Schedule } from './pages/schedule/schedule';
import { Dashboard } from './pages/dashboard/dashboard';
import { ManageVets } from './pages/manage-vets/manage-vets';
import { ManageUsers } from './pages/manage-users/manage-users';

// טבלת הניווט: איזו כתובת מציגה איזה מסך, ומי רשאי להיכנס אליו (roleGuard)
export const routes: Routes = [
  // מסכים פתוחים לכולם
  { path: 'login', component: Login },
  { path: 'register', component: Register },

  // ממשק בעלי חיות המחמד
  { path: 'my-pets', component: MyPets, canActivate: [roleGuard('Owner')] },
  { path: 'pets/new', component: PetForm, canActivate: [roleGuard('Owner')] },
  { path: 'chat', component: Chat, canActivate: [roleGuard('Owner')] },

  // ממשק וטרינר / מנהל
  { path: 'pets', component: PetList, canActivate: [roleGuard('Vet', 'Admin')] },
  { path: 'schedule', component: Schedule, canActivate: [roleGuard('Vet')] },             // שעות העבודה שלי
  { path: 'vets/:id/schedule', component: Schedule, canActivate: [roleGuard('Admin')] },  // שעות העבודה של וטרינר מסוים

  // ממשק מנהל
  { path: 'dashboard', component: Dashboard, canActivate: [roleGuard('Admin')] },
  { path: 'vets', component: ManageVets, canActivate: [roleGuard('Admin')] },
  { path: 'users', component: ManageUsers, canActivate: [roleGuard('Admin')] },

  // מסכים משותפים לכל משתמש מחובר (השרת מחזיר לכל אחד רק את המידע שמותר לו)
  { path: 'pets/:id', component: PetProfile, canActivate: [roleGuard()] },
  { path: 'pets/:id/edit', component: PetForm, canActivate: [roleGuard()] },
  { path: 'book', component: BookAppointment, canActivate: [roleGuard()] },
  { path: 'appointments', component: Appointments, canActivate: [roleGuard()] },
  { path: 'profile', component: Profile, canActivate: [roleGuard()] },

  // הכתובת הראשית וכל כתובת לא מוכרת - הפניה לדף הבית לפי התפקיד
  { path: '**', canActivate: [homeRedirectGuard], component: Login },
];
