import { Component, inject, signal, computed, OnDestroy } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet, ActivatedRoute } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Api, Area, Location, Page, Status, age, message } from './api';
import { Realtime } from './realtime';

@Component({selector:'qb-icon', standalone:true, inputs:['name'], template:`<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><use [attr.href]="'#i-' + name"/></svg>`})
export class Icon { name = ''; }

@Component({selector:'qb-root', standalone:true, imports:[RouterOutlet, RouterLink, RouterLinkActive, Icon], template:`
<svg class="sprite" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
<symbol id="i-grid" viewBox="0 0 24 24"><rect x="3" y="3" width="7" height="7" rx="2"/><rect x="14" y="3" width="7" height="7" rx="2"/><rect x="3" y="14" width="7" height="7" rx="2"/><rect x="14" y="14" width="7" height="7" rx="2"/></symbol>
<symbol id="i-map" viewBox="0 0 24 24"><path d="m3 6 6-3 6 3 6-3v15l-6 3-6-3-6 3zM9 3v15m6-12v15"/></symbol>
<symbol id="i-pin" viewBox="0 0 24 24"><path d="M20 10c0 5-8 11-8 11S4 15 4 10a8 8 0 1 1 16 0Z"/><circle cx="12" cy="10" r="2.5"/></symbol>
<symbol id="i-book" viewBox="0 0 24 24"><path d="M6 4h12v17l-6-4-6 4z"/></symbol>
<symbol id="i-bell" viewBox="0 0 24 24"><path d="M18 9a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M9 21h6"/></symbol>
<symbol id="i-user" viewBox="0 0 24 24"><circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/></symbol>
<symbol id="i-clock" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/></symbol>
<symbol id="i-people" viewBox="0 0 24 24"><circle cx="9" cy="8" r="3"/><path d="M2 20a7 7 0 0 1 14 0m1-15a3 3 0 0 1 0 6m2 3a6 6 0 0 1 3 6"/></symbol>
<symbol id="i-search" viewBox="0 0 24 24"><circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/></symbol>
<symbol id="i-arrow" viewBox="0 0 24 24"><path d="M4 12h15m-6-6 6 6-6 6"/></symbol>
<symbol id="i-shield" viewBox="0 0 24 24"><path d="M12 2 3 6v6c0 5 5 8 9 10 4-2 9-5 9-10V6z"/><path d="m8 12 3 3 5-6"/></symbol>
<symbol id="i-pulse" viewBox="0 0 24 24"><path d="M2 12h5l3-8 4 16 3-8h5"/></symbol>
<symbol id="i-menu" viewBox="0 0 24 24"><path d="M3 6h18M3 12h18M3 18h18"/></symbol>
</svg>
<div class="shell">
  <aside class="sidebar" [class.open]="menu()">
    <a class="brand" routerLink="/" (click)="menu.set(false)"><span class="brandmark"><svg viewBox="0 0 36 36" fill="none"><path d="M7 11h15a7 7 0 0 1 0 14h-3l5 5M7 17h12M7 23h8" stroke="white" stroke-width="3.4" stroke-linecap="round" stroke-linejoin="round"/></svg></span><span>QueueBlind<small>QUEUE INTELLIGENCE</small></span></a>
    <div class="nav-caption">WORKSPACE</div>
    <nav (click)="menu.set(false)">
      <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{exact:true}"><qb-icon name="grid"/> Overview</a>
      <a routerLink="/discover" routerLinkActive="active"><qb-icon name="map"/> Discover locations</a>
      <a routerLink="/account/saved" routerLinkActive="active"><qb-icon name="book"/> Saved locations</a>
      <a routerLink="/account/alerts" routerLinkActive="active"><qb-icon name="bell"/> Alerts</a>
      @if (api.role('Staff') || api.role('Administrator')) { <a routerLink="/staff" routerLinkActive="active"><qb-icon name="pulse"/> Staff workspace</a> }
      @if (api.role('Administrator')) { <a routerLink="/admin" routerLinkActive="active"><qb-icon name="shield"/> Administration</a> }
    </nav>
    <div class="side-bottom"><div class="side-note"><span class="note-icon"><qb-icon name="pulse"/></span><div><strong>Queue intelligence</strong><small>Live insights, in one place</small></div></div>
      @if (api.session(); as s) { <a class="account-link" routerLink="/account/profile"><qb-icon name="user"/> {{s.name}}</a> }
      @else { <a class="account-link" routerLink="/login"><qb-icon name="user"/> Sign in to your account</a> }
    </div>
  </aside>
  <div class="main">
    <header class="topbar"><button class="menu-button" (click)="menu.set(!menu())" aria-label="Toggle navigation"><qb-icon name="menu"/></button>
      <div class="top-label"><span class="top-dot"></span> Queue intelligence <span class="top-divider">/</span> <span class="muted">Workspace</span></div>
      <div class="top-actions">@if (api.session(); as s) { <a routerLink="/account/profile" class="text-link">{{s.name}}</a><button class="btn secondary small" (click)="logout()">Sign out</button> } @else { <a routerLink="/login" class="text-link">Sign in</a><a class="btn primary small" routerLink="/register">Create account</a> }</div>
    </header>
    <main><router-outlet/></main>
  </div>
</div>`})
export class Shell {
  api = inject(Api); router = inject(Router); menu = signal(false);
  logout() { this.api.logout(); void this.router.navigateByUrl('/'); }
}

@Component({selector:'qb-discover', standalone:true, imports:[RouterLink, ReactiveFormsModule, Icon], template:`
<section class="hero">
  <div class="hero-copy"><div class="eyebrow light"><span class="live-dot"></span> QUEUE INTELLIGENCE PLATFORM</div>
    <h1>Know the queue<br>before you go.</h1>
    <p>Explore nearby service locations, compare waiting times, and plan your visit with live queue insights.</p>
    <a class="hero-button" href="#locations">Explore locations <qb-icon name="arrow"/></a>
  </div>
  <div class="hero-art" aria-hidden="true">
    <svg viewBox="0 0 420 260" fill="none" preserveAspectRatio="xMidYMid slice">
      <defs><pattern id="gridpat" width="30" height="30" patternUnits="userSpaceOnUse" patternTransform="rotate(-18)"><path d="M30 0H0V30" stroke="#71b6b4" stroke-opacity=".15"/></pattern></defs>
      <rect width="420" height="260" fill="url(#gridpat)"/>
      <g stroke="#70b5b0" stroke-opacity=".34" stroke-width="2">
       <path d="M-30 86 110 46l81 33 112-42 146 46M-20 141l120-33 90 37 116-48 132 33M-15 211l130-47 83 32 117-39 124 25M46-25l43 72 21 61 24 57 55 116M142-20l49 99 5 65 40 52 27 82M263-20l40 57 3 60 9 60 51 121M357-20l-14 62 17 68 22 64 28 100"/>
      </g>
      <circle cx="193" cy="116" r="53" fill="#47c9b5" fill-opacity=".08" stroke="#64d4c0" stroke-opacity=".3"/>
      <circle cx="193" cy="116" r="32" fill="#47c9b5" fill-opacity=".14" stroke="#64d4c0" stroke-opacity=".5"/>
      <path d="M193 86c-12 0-21 9-21 20 0 15 21 31 21 31s21-16 21-31c0-11-9-20-21-20Z" fill="#63d8c1"/><circle cx="193" cy="106" r="7" fill="#163d48"/>
      <circle cx="308" cy="69" r="7" fill="#65d8c2"/><circle cx="101" cy="172" r="6" fill="#65d8c2"/>
    </svg>
    <div class="map-label"><span class="live-dot"></span> Live queue network</div>
  </div>
</section>
<section class="metrics" aria-label="Network overview">
  <div class="metric"><span class="metric-icon teal"><qb-icon name="pin"/></span><div><small>Locations</small><strong>{{total()}}</strong></div></div>
  <div class="metric"><span class="metric-icon blue"><qb-icon name="people"/></span><div><small>People waiting</small><strong>{{people()}}</strong></div></div>
  <div class="metric"><span class="metric-icon amber"><qb-icon name="clock"/></span><div><small>Avg. wait</small><strong>{{average()}}</strong></div></div>
</section>
<section id="locations" class="locations">
  <div class="section-head"><div><div class="eyebrow">LOCATION NETWORK</div><h2>Discover locations</h2><p class="muted">Compare current queues across service locations.</p></div>
    <button class="btn secondary small" type="button" (click)="nearby()"><qb-icon name="pin"/>{{coords()?'Clear location':'Use my location'}}</button></div>
  <form class="filters" [formGroup]="form" (ngSubmit)="search()">
    <label class="searchbox"><qb-icon name="search"/><input formControlName="search" placeholder="Search locations or addresses" aria-label="Search locations"></label>
    <select formControlName="category" aria-label="Filter by category" (change)="search()"><option value="">All categories</option><option>Healthcare</option><option>Government</option><option>Banking</option><option>Restaurant</option><option>Other</option></select>
    <select formControlName="sort" aria-label="Sort locations" (change)="search()"><option value="">Name</option><option value="wait">Shortest wait</option>@if(coords()){<option value="near">Nearest</option>}</select>
    <button class="btn primary" type="submit">Search</button>
  </form>
  @if(geoError()){<p class="muted" role="status">{{geoError()}}</p>}
  @if (loading()) { <div class="empty">Loading locations…</div> }
  @else if (error()) { <div class="empty error" role="alert">{{error()}} <button class="btn secondary" (click)="load()">Retry</button></div> }
  @else if (!items().length) { <div class="empty">No locations match your search.</div> }
  @else {
    <div class="cards">
    @for (loc of items(); track loc.id) {
      <a class="location-card" [routerLink]="['/locations',loc.id]">
        <div class="card-top"><span class="category-icon"><qb-icon name="pin"/></span><span class="tag">{{loc.category}}</span></div>
        <h3>{{loc.name}}</h3><div class="address"><qb-icon name="pin"/> {{loc.address}} @if(coords()){ · {{distance(loc)}} km }</div>
        <div class="card-stats"><div><small>Queue</small><strong>{{count(loc)}} <em>people</em></strong></div><div><small>Est. wait</small><strong>{{minutes(loc)}} <em>min</em></strong></div></div>
        <div class="card-footer"><span class="status" [class.high]="status(loc)==='High'" [class.unknown]="status(loc)==='Unknown'"><i></i>{{status(loc)}}</span><span>{{fresh(loc)}}</span><qb-icon name="arrow"/></div>
      </a>
    }
    </div>
    @if (total() > 20) { <div class="pager"><button class="btn secondary" [disabled]="page()===1" (click)="move(-1)">Previous</button><span>Page {{page()}}</span><button class="btn secondary" [disabled]="page()*20>=total()" (click)="move(1)">Next</button></div> }
  }
</section>`})
export class Discover implements OnDestroy {
  api = inject(Api); rt = inject(Realtime); fb = inject(FormBuilder);
  form = this.fb.nonNullable.group({search:'', category:'', sort:''});
  coords = signal<{latitude:number;longitude:number}|null>(null); geoError = signal('');
  items = signal<Location[]>([]); total = signal(0); page = signal(1); loading = signal(true); error = signal('');
  all = computed(() => this.items().flatMap(x => x.statuses).filter(x => x.count !== null));
  people = computed(() => this.all().reduce((a,b)=>a+(b.count || 0),0).toFixed(0));
  average = computed(() => {const a=this.all().filter(x=>x.minutes!==null); return a.length ? (a.reduce((s,x)=>s+(x.minutes||0),0)/a.length).toFixed(0)+' min' : '—';});
  constructor() { void this.load(); }
  async load() {
    this.loading.set(true); this.error.set('');
    try {
      const f=this.form.getRawValue(); const c=this.coords();
      const p=await this.api.get<Page>('locations?'+new URLSearchParams({...f, ...(c && f.sort==='near'?{latitude:String(c.latitude),longitude:String(c.longitude)}:{}),page:String(this.page()),size:'20'}));
      this.items.set(p.items); this.total.set(p.total);
      this.rt.start(p.items.flatMap(x=>x.areas.map(a=>a.id)), s=>this.items.update(rows=>rows.map(l=>({...l,statuses:l.statuses.map(v=>v.areaId===s.areaId?s:v)}))));
    } catch(e) { this.error.set(message(e)); } finally { this.loading.set(false); }
  }
  move(n:number) { this.page.update(x=>x+n); void this.load(); }
  search() { this.page.set(1); void this.load(); }
  nearby() {
    this.geoError.set('');
    if(this.coords()){this.coords.set(null);this.form.controls.sort.setValue('');this.search();return;}
    if(!navigator.geolocation){this.geoError.set('Location is unavailable in this browser.');return;}
    navigator.geolocation.getCurrentPosition(p=>{
      this.coords.set({latitude:p.coords.latitude,longitude:p.coords.longitude});
      this.form.controls.sort.setValue('near');this.search();
    },()=>this.geoError.set('Location access was unavailable. You can still search by address.'),{timeout:10000});
  }
  distance(l:Location) {
    const c=this.coords(); if(!c)return '—';
    const rad=(n:number)=>n*Math.PI/180;
    const a=Math.sin(rad(l.latitude-c.latitude)/2)**2+Math.cos(rad(c.latitude))*Math.cos(rad(l.latitude))*Math.sin(rad(l.longitude-c.longitude)/2)**2;
    return (6371*2*Math.asin(Math.sqrt(Math.min(1,a)))).toFixed(1);
  }
  count(l:Location) { const a=l.statuses.filter(x=>x.count!==null); return a.length ? a.reduce((s,x)=>s+(x.count||0),0).toFixed(0) : '—'; }
  minutes(l:Location) { const a=l.statuses.map(x=>x.minutes).filter((x):x is number=>x!==null); return a.length ? Math.min(...a).toFixed(0) : '—'; }
  status(l:Location) { return l.statuses.some(x=>x.status==='High')?'High':l.statuses.some(x=>x.status==='Moderate')?'Moderate':l.statuses.some(x=>x.status==='Low')?'Low':'Unknown'; }
  fresh(l:Location) { return age(l.statuses[0]?.observedAt || null); }
  ngOnDestroy() { this.rt.stop(); }
}
