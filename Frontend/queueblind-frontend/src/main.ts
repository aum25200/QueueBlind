import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, Routes } from '@angular/router';
import { Shell, Discover } from './pages';
import { Detail, Auth, Account } from './workflows';
import { Workspace } from './workspace';
import { authInterceptor } from './api';

const routes: Routes = [
  {path:'', component:Discover}, {path:'discover', component:Discover},
  {path:'locations/:id', component:Detail}, {path:'login', component:Auth}, {path:'register', component:Auth},
  {path:'account/:section', component:Account}, {path:'staff', component:Workspace}, {path:'admin', component:Workspace},
  {path:'**', redirectTo:''}
];
bootstrapApplication(Shell, {providers:[provideRouter(routes), provideHttpClient(withInterceptors([authInterceptor]))]}).catch(console.error);
