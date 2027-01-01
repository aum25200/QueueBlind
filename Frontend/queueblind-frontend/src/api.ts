import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
declare global { interface Window { QUEUEBLIND_API?: string; } }
export const API = (window.QUEUEBLIND_API || 'http://localhost:5000').replace(/\/$/, '');
export interface Session { token: string; name: string; roles: string[]; id: string }
export interface Area { id: string; name: string; averageServiceMinutes?: number; counters?: {id:string; name:string; active:boolean}[] }
export interface Status { areaId: string; count: number | null; minutes: number | null; confidence: number; status: string; observedAt: string | null }
export interface Location { id: string; name: string; address: string; category: string; latitude: number; longitude: number; areas: Area[]; statuses: Status[] }
export interface Page { total: number; page: number; size: number; items: Location[] }
@Injectable({providedIn:'root'})
export class Api {
  private http = inject(HttpClient);
  session = signal<Session | null>(this.load());
  private load(): Session | null { try { return JSON.parse(sessionStorage.getItem('qb-session') || 'null'); } catch { return null; } }
  async get<T>(path: string): Promise<T> { return firstValueFrom(this.http.get<T>(API + '/api/' + path)); }
  async post<T>(path: string, body: unknown): Promise<T> { return firstValueFrom(this.http.post<T>(API + '/api/' + path, body)); }
  async put<T>(path: string, body: unknown): Promise<T> { return firstValueFrom(this.http.put<T>(API + '/api/' + path, body)); }
  async delete<T>(path: string): Promise<T> { return firstValueFrom(this.http.delete<T>(API + '/api/' + path)); }
  async authenticate(mode: string, body: unknown) {
    const s = await this.post<Session>('auth/' + mode, body);
    sessionStorage.setItem('qb-session', JSON.stringify(s)); this.session.set(s);
  }
  logout() { sessionStorage.removeItem('qb-session'); this.session.set(null); }
  role(role: string) { return this.session()?.roles.includes(role) ?? false; }
}
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(Api).session()?.token;
  return next(token && req.url.startsWith(API + '/') ? req.clone({setHeaders: {Authorization: 'Bearer ' + token}}) : req);
};
export function message(e: unknown): string {
  const err = e as {error?: {error?: string; errors?: unknown}; status?: number};
  return err?.error?.error || (err?.status === 0 ? 'Cannot reach the API. Check the server connection.' : 'The request could not be completed. Please check your input and try again.');
}
export function age(at: string | null): string {
  if (!at) return 'No recent data';
  const n = Math.max(0, Math.floor((Date.now() - new Date(at).getTime()) / 60000));
  return n < 1 ? 'Just now' : n + ' min ago';
}
