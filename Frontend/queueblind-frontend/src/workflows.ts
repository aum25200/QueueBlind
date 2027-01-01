import { Component, inject, signal, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Api, Location, Page, Status, age, message } from './api';
import { Icon } from './pages';
import { Realtime } from './realtime';

@Component({selector:'qb-auth', standalone:true, imports:[ReactiveFormsModule, RouterLink], template:`
<div class="narrow panel"><div class="eyebrow">QUEUEBLIND ACCOUNT</div><h1>{{register?'Create an account':'Welcome back'}}</h1>
<p class="muted">{{register?'Save locations, report queues, and set alerts.':'Sign in to your QueueBlind workspace.'}}</p>
<form [formGroup]="form" (ngSubmit)="submit()" class="stack">
 @if(register){<label>Full name<input formControlName="name" autocomplete="name"></label>}
 <label>Email address<input formControlName="email" type="email" autocomplete="email"></label>
 <label>Password<input formControlName="password" type="password" [attr.autocomplete]="register?'new-password':'current-password'"></label>
 @if(register){<small class="muted">Use at least 12 characters.</small>}
 @if(error()){<p role="alert" class="error">{{error()}}</p>}
 <button class="btn primary" [disabled]="form.invalid || busy()">{{busy()?'Please wait…':register?'Create account':'Sign in'}}</button>
</form><p class="muted">{{register?'Already have an account?':'New to QueueBlind?'}} <a [routerLink]="register?'/login':'/register'">{{register?'Sign in':'Create an account'}}</a></p></div>`})
export class Auth {
  route=inject(ActivatedRoute); api=inject(Api); router=inject(Router); fb=inject(FormBuilder);
  register=this.route.snapshot.routeConfig?.path==='register';
  form=this.fb.nonNullable.group({name:['',this.register?Validators.required:[]],email:['',[Validators.required,Validators.email]],password:['',[Validators.required,Validators.minLength(this.register?12:1)]]});
  error=signal(''); busy=signal(false);
  async submit(){ if(this.form.invalid)return; this.busy.set(true); this.error.set('');
    try {await this.api.authenticate(this.register?'register':'login',this.form.getRawValue()); await this.router.navigateByUrl('/');}
    catch(e){this.error.set(message(e));} finally{this.busy.set(false);} }
}

@Component({selector:'qb-detail', standalone:true, imports:[RouterLink, ReactiveFormsModule, Icon], template:`
<a routerLink="/discover" class="back">← Discover locations</a>
@if(error()){<div class="empty error" role="alert">{{error()}}</div>}
@if(loc(); as l){
  <div class="page-heading"><div class="eyebrow">LOCATION DETAILS</div><h1>{{l.name}}</h1><p class="muted"><qb-icon name="pin"/> {{l.address}} · {{l.category}}</p>
  @if(api.session()){<button class="btn secondary" (click)="save()">{{saved()?'Remove from saved':'Save location'}}</button>}</div>
  @for(a of l.areas; track a.id){
    <section class="panel area-panel"><div class="section-head"><div><div class="eyebrow">SERVICE AREA</div><h2>{{a.name}}</h2></div><span class="status"><i></i>{{status(a.id)?.status || 'Unknown'}}</span></div>
      <div class="detail-stats"><div><small>People waiting</small><strong>{{status(a.id)?.count ?? '—'}}</strong></div>
      <div><small>Estimated wait</small><strong>{{status(a.id)?.minutes ?? '—'}} min</strong></div>
      <div><small>Last observation</small><strong>{{age(status(a.id)?.observedAt || null)}}</strong></div></div>
      @if(history()[a.id]; as points){ @if(points.length > 1){
        <div class="history-chart"><small class="muted">Recent queue history · oldest to newest</small>
        <svg viewBox="0 0 300 65" preserveAspectRatio="none" role="img" aria-label="Recent queue counts">
          <path d="M0 60H300" stroke="#dce5eb" fill="none"/>
          <polyline [attr.points]="chart(points)" stroke="#087d70" stroke-width="2.5" fill="none" vector-effect="non-scaling-stroke"/>
        </svg></div>
      }}
      @if(api.session()){
       <div class="inline-actions"><button class="btn secondary" (click)="selected.set(selected()===a.id?'':a.id)">Report or set alert</button></div>
       @if(selected()===a.id){<form class="inline-form" [formGroup]="report" (ngSubmit)="submit(a.id)">
         <label>People observed<input type="number" min="0" max="10000" formControlName="count"></label>
         <label>Wait in minutes (optional)<input type="number" min="0" max="1440" formControlName="wait"></label>
         <button class="btn primary" [disabled]="report.invalid">Submit report</button></form>
         <form class="inline-form" [formGroup]="alert" (ngSubmit)="setAlert(a.id)"><label>Alert at this many people<input type="number" min="1" max="10000" formControlName="threshold"></label><button class="btn secondary" [disabled]="alert.invalid">Set alert</button></form>}
      }
    </section>
  }
  @if(notice()){<p class="notice" role="status">{{notice()}}</p>}
} @else if(!error()){<div class="empty">Loading location…</div>}`})
export class Detail implements OnDestroy {
  route=inject(ActivatedRoute); api=inject(Api); rt=inject(Realtime); fb=inject(FormBuilder); age=age;
  loc=signal<Location|null>(null); error=signal(''); notice=signal(''); saved=signal(false); selected=signal('');
  history=signal<Record<string, {estimatedCount:number}[]>>({});
  report=this.fb.nonNullable.group({count:[0,[Validators.required,Validators.min(0),Validators.max(10000)]],wait:[null as number|null,[Validators.min(0),Validators.max(1440)]]});
  alert=this.fb.nonNullable.group({threshold:[10,[Validators.required,Validators.min(1),Validators.max(10000)]]});
  constructor(){void this.load();}
  async load(){try{const id=this.route.snapshot.paramMap.get('id')!; const l=await this.api.get<Location>('locations/'+id); this.loc.set(l);
    if(this.api.session()) this.saved.set((await this.api.get<string[]>('auth/saved')).includes(id));
    this.rt.start(l.areas.map(a=>a.id),s=>this.update(s));
    for(const a of l.areas) {
      const h=await this.api.get<{estimatedCount:number}[]>('locations/areas/'+a.id+'/history');
      this.history.update(old=>({...old,[a.id]:h.reverse()}));
    }
  }catch(e){this.error.set(message(e));}}
  chart(points:{estimatedCount:number}[]) {
    const max=Math.max(1,...points.map(p=>p.estimatedCount));
    return points.map((p,i)=>(i*300/(points.length-1)).toFixed(1)+','+(60-55*p.estimatedCount/max).toFixed(1)).join(' ');
  }
  update(s:Status){this.loc.update(l=>l?{...l,statuses:l.statuses.map(x=>x.areaId===s.areaId?s:x)}:l);}
  status(id:string){return this.loc()?.statuses.find(x=>x.areaId===id);}
  async save(){try{await this.api.put('auth/saved/'+this.loc()!.id+'?saved='+!this.saved(),{});this.saved.update(x=>!x);}catch(e){this.error.set(message(e));}}
  async submit(id:string){if(this.report.invalid)return;try{const f=this.report.getRawValue();this.update(await this.api.post<Status>('locations/areas/'+id+'/reports',{count:f.count,waitMinutes:f.wait}));this.notice.set('Report submitted.');this.selected.set('');}catch(e){this.error.set(message(e));}}
  async setAlert(id:string){try{await this.api.put('auth/alerts/'+id,this.alert.getRawValue().threshold);this.notice.set('Queue alert saved.');this.selected.set('');}catch(e){this.error.set(message(e));}}
  ngOnDestroy(){this.rt.stop();}
}

interface AlertRow {id:string;serviceAreaId:string;threshold:number}
interface Notice {id:string;message:string;read:boolean}
@Component({selector:'qb-account', standalone:true, imports:[RouterLink], template:`
<div class="page-heading"><div class="eyebrow">YOUR WORKSPACE</div><h1>{{title}}</h1><p class="muted">Manage your QueueBlind account and activity.</p></div>
@if(!api.session()){<div class="empty">Sign in to access your workspace. <a class="btn primary" routerLink="/login">Sign in</a></div>}
@else if(error()){<div class="empty error">{{error()}}</div>}
@else if(section()==='profile'){<div class="panel"><h2>Profile</h2><p>{{profile()}}</p></div>}
@else if(section()==='saved'){
 @for(l of locations();track l.id){<a class="panel list-row" [routerLink]="['/locations',l.id]"><strong>{{l.name}}</strong><span>{{l.address}} →</span></a>}
 @empty{<div class="empty">No saved locations yet. <a routerLink="/discover">Discover locations</a></div>}
}
@else {
 <h2>Subscriptions</h2>
 @for(a of alerts();track a.id){<div class="panel list-row"><span>{{areaName(a.serviceAreaId)}} · {{a.threshold}} people</span><button class="btn secondary" (click)="remove(a.serviceAreaId)">Remove</button></div>}
 @empty{<div class="empty">Set an alert from a location’s service area.</div>}
 <h2>Notifications</h2>
 @for(n of notices();track n.id){<div class="panel list-row"><span>{{n.message}}</span><button class="btn secondary" [disabled]="n.read" (click)="read(n.id)">{{n.read?'Read':'Mark read'}}</button></div>}
 @empty{<div class="empty">No notifications yet.</div>}
}`})
export class Account {
  api=inject(Api); route=inject(ActivatedRoute); section=signal(''); error=signal(''); profile=signal('');
  locations=signal<Location[]>([]); alerts=signal<AlertRow[]>([]); notices=signal<Notice[]>([]); names=signal<Record<string,string>>({});
  get title(){return this.section()==='saved'?'Saved locations':this.section()==='profile'?'Your profile':'Queue alerts';}
  constructor(){this.route.paramMap.subscribe(p=>{this.section.set(p.get('section')||'profile');void this.load();});}
  async load(){if(!this.api.session())return;try{
    if(this.section()==='profile'){const p=await this.api.get<{displayName:string;email:string;roles:string[]}>('auth/profile');this.profile.set(p.displayName+' · '+p.email+' · '+p.roles.join(', '));}
    else if(this.section()==='saved'){const ids=await this.api.get<string[]>('auth/saved');this.locations.set(await Promise.all(ids.map(id=>this.api.get<Location>('locations/'+id))));}
    else{this.alerts.set(await this.api.get<AlertRow[]>('auth/alerts'));this.notices.set(await this.api.get<Notice[]>('auth/notifications'));
      const p=await this.api.get<Page>('locations?size=100');this.names.set(Object.fromEntries(p.items.flatMap(l=>l.areas.map(a=>[a.id,l.name+' · '+a.name]))));}
  }catch(e){this.error.set(message(e));}}
  areaName(id:string){return this.names()[id]||id;}
  async remove(id:string){try{await this.api.delete('auth/alerts/'+id);await this.load();}catch(e){this.error.set(message(e));}}
  async read(id:string){try{await this.api.put('auth/notifications/'+id+'/read',{});await this.load();}catch(e){this.error.set(message(e));}}
}
