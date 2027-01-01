import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Api, message } from './api';

interface Counter {id:string;name:string;active:boolean}
interface Area {id:string;name:string;averageServiceMinutes:number;counters:Counter[]}
interface Site {id:string;name:string;areas:Area[]}
interface Action {label:string;path:string;method:'POST'|'PUT';fields:string[]}
const actions:Action[] = [
  {label:'Update organization',path:'admin/organization',method:'PUT',fields:['name']},
  {label:'Create location',path:'admin/locations',method:'POST',fields:['name','address','category','latitude','longitude']},
  {label:'Update location',path:'admin/locations/{location}',method:'PUT',fields:['location','name','address','category','latitude','longitude']},
  {label:'Create service area',path:'admin/locations/{location}/areas',method:'POST',fields:['location','name','averageServiceMinutes']},
  {label:'Update service area',path:'admin/areas/{area}',method:'PUT',fields:['area','name','averageServiceMinutes']},
  {label:'Create counter',path:'admin/areas/{area}/counters',method:'POST',fields:['area','name','active']},
  {label:'Create staff account',path:'admin/staff',method:'POST',fields:['location','email','password','name']},
  {label:'Update staff assignment',path:'admin/staff/{user}/locations/{location}',method:'PUT',fields:['user','location','assigned']},
  {label:'Register camera',path:'admin/areas/{area}/cameras',method:'POST',fields:['area','name']}
];
@Component({selector:'qb-workspace', standalone:true, imports:[ReactiveFormsModule,RouterLink], template:`
<div class="page-heading"><div class="eyebrow">OPERATIONS</div><h1>{{admin?'Administration':'Staff workspace'}}</h1><p class="muted">Manage assigned service locations and queue operations.</p></div>
@if(!api.session()){<div class="empty">Please <a routerLink="/login">sign in</a> to continue.</div>}
@else if(admin && !api.role('Administrator') || !api.role('Staff') && !api.role('Administrator')){<div class="empty error">Your account does not have access to this workspace.</div>}
@else {
 @if(error()){<p class="error notice" role="alert">{{error()}}</p>}
 @if(notice()){<p class="notice" role="status">{{notice()}}</p>}
 <section class="panel"><div class="eyebrow">ASSIGNED NETWORK</div><h2>Service locations</h2>
 @for(l of sites();track l.id){<div class="site-block"><h3>{{l.name}}</h3>
 @if(admin){<button class="btn secondary small" (click)="archive(l.id)">Archive location</button>}
 @for(a of l.areas;track a.id){<div class="area-block"><strong>{{a.name}}</strong><p class="muted">Average service time · {{a.averageServiceMinutes}} min</p>
 <form class="inline-form" (ngSubmit)="count(a.id)" [formGroup]="counts"><label>People waiting<input type="number" formControlName="count" min="0" max="10000"></label><button class="btn primary" [disabled]="counts.invalid">Update queue</button></form>
 <form class="inline-form" (ngSubmit)="duration(a.id)" [formGroup]="durations"><label>Service minutes<input type="number" formControlName="minutes" min=".1" max="480"></label><button class="btn secondary" [disabled]="durations.invalid">Update duration</button></form>
 <form class="inline-form" (ngSubmit)="rate(a.id)" [formGroup]="rates"><label>Departures per minute<input type="number" formControlName="rate" min="0" max="1000" step="any"></label><button class="btn secondary" [disabled]="rates.invalid">Update rate</button></form>
 <button class="btn secondary small" (click)="predictions(a.id)">Record actual wait</button>
 @if(predictionArea()===a.id){
 @for(p of predictionRows();track p.id){<form class="inline-form" [formGroup]="actual" (ngSubmit)="record(p.id)"><label>Predicted {{p.minutes}} min · actual minutes<input type="number" formControlName="minutes" min="0" max="1440"></label><button class="btn secondary small" [disabled]="actual.invalid">Save actual</button></form>}
 @empty{<p class="muted">No predictions recorded yet.</p>}
 }
 @for(c of a.counters;track c.id){<div class="list-row"><span>{{c.name}} · {{c.active?'Active':'Closed'}}</span><button class="btn secondary small" (click)="counter(a.id,c)">{{c.active?'Close':'Open'}}</button></div>}
 </div>}
 </div>} @empty{<p class="muted">No assigned locations.</p>}
 </section>
 @if(admin){
 <section class="panel"><div class="eyebrow">MANAGEMENT</div><h2>Manage network</h2>
 <form class="stack" [formGroup]="form" (ngSubmit)="execute()">
 <label>Operation<select [value]="selected()" (change)="choose($any($event.target).value)">
 @for(a of operations;track a.label;let i=$index){<option [value]="i">{{a.label}}</option>}</select></label>
 @for(field of operations[selected()].fields;track field){
 <label>{{label(field)}}
 @if(field==='location'){<select [formControlName]="field"><option value="">Select location</option>@for(l of sites();track l.id){<option [value]="l.id">{{l.name}}</option>}</select>}
 @else if(field==='user'){<select [formControlName]="field"><option value="">Select user</option>@for(u of users();track u.id){<option [value]="u.id">{{u.displayName}} · {{u.email}}</option>}</select>}
 @else if(field==='area'){<select [formControlName]="field"><option value="">Select service area</option>@for(a of areas();track a.id){<option [value]="a.id">{{a.name}}</option>}</select>}
 @else if(field==='active' || field==='assigned'){<select [formControlName]="field"><option value="true">Yes</option><option value="false">No</option></select>}
 @else {<input [formControlName]="field" [type]="field==='password'?'password':field==='email'?'email':['latitude','longitude','averageServiceMinutes'].includes(field)?'number':'text'" step="any">}
 </label>}
 <button class="btn primary" [disabled]="form.invalid || busy()">Submit operation</button>
 </form></section>
 <section class="panel"><div class="eyebrow">ADMINISTRATION</div><h2>Records and moderation</h2>
 <div class="tabs">@for(tab of tabs;track tab){<button class="btn secondary small" (click)="records(tab)">{{tab}}</button>}</div>
 @if(!tab()){<p class="muted">Select a record type to view its data.</p>}
 @if(tab()!=='users' && tab()!=='reports' && recordRows().length){
 <div class="table-wrap"><table><thead><tr>@for(col of columns();track col){<th>{{label(col)}}</th>}</tr></thead>
 <tbody>@for(row of recordRows();track $index){<tr>@for(col of columns();track col){<td>{{format(row[col])}}</td>}</tr>}</tbody></table></div>
 }
 @if(tab() && !recordRows().length){<p class="muted">No records available.</p>}
 @if(tab()==='reports'){ @for(r of reports();track r.id){<div class="list-row"><span>{{r.count}} people · {{r.status}}</span><div class="tabs"><button class="btn secondary small" (click)="moderate(r.id,'Accepted')">Accept</button><button class="btn secondary small" (click)="moderate(r.id,'Rejected')">Reject</button></div></div>}}
 @if(tab()==='users'){ @for(u of users();track u.id){<div class="list-row"><span>{{u.displayName}} · {{u.email}}</span><div class="tabs">
 <button class="btn secondary small" (click)="disable(u.id,true)">Disable</button><button class="btn secondary small" (click)="disable(u.id,false)">Enable</button></div></div>}}
 </section>
 }
 @if(!admin){<section class="panel"><h2>Camera monitoring</h2>
 @for(c of cameras();track c.id){<div class="list-row"><strong>{{c.name}}</strong><span>{{c.online?'Online':'Offline'}} · {{c.lastSeenAt?'Last seen '+c.lastSeenAt:'No observations yet'}}</span></div>}
 @empty{<p class="muted">No cameras assigned.</p>}</section>}
}`})
export class Workspace {
 api=inject(Api); route=inject(ActivatedRoute); fb=inject(FormBuilder);
 admin=this.route.snapshot.routeConfig?.path==='admin';
 operations=actions; selected=signal(0); sites=signal<Site[]>([]); areas=()=>this.sites().flatMap(l=>l.areas);
 error=signal(''); notice=signal(''); busy=signal(false);
 counts=this.fb.nonNullable.group({count:[0,[Validators.required,Validators.min(0),Validators.max(10000)]]});
 durations=this.fb.nonNullable.group({minutes:[5,[Validators.required,Validators.min(.1),Validators.max(480)]]});
 rates=this.fb.nonNullable.group({rate:[1,[Validators.required,Validators.min(0),Validators.max(1000)]]});
 form=this.fb.nonNullable.group<Record<string, string>>({});
 tabs=['users','cameras','reports','analytics','audit']; tab=signal('');
 recordRows=signal<Record<string,unknown>[]>([]); columns=()=>Object.keys(this.recordRows()[0]||{});
 reports=signal<{id:string;count:number;status:string}[]>([]);
 users=signal<{id:string;displayName:string;email:string}[]>([]);
  cameras=signal<{id:string;name:string;lastSeenAt:string|null;online:boolean}[]>([]);
  predictionArea=signal(''); predictionRows=signal<{id:string;minutes:number}[]>([]);
  actual=this.fb.nonNullable.group({minutes:[0,[Validators.required,Validators.min(0),Validators.max(1440)]]});
 constructor(){this.choose('0'); if(this.api.session()) void this.load();}
 async load(){try{this.sites.set(await this.api.get<Site[]>('staff/locations'));this.cameras.set(await this.api.get('staff/cameras'));
   if(this.admin && this.api.role('Administrator')) this.users.set(await this.api.get('admin/users'));
 }catch(e){this.error.set(message(e));}}
 label(s:string){return ({averageServiceMinutes:'Average service minutes',location:'Location',area:'Service area'} as Record<string,string>)[s]||s.charAt(0).toUpperCase()+s.slice(1);}
 choose(n:string){this.selected.set(Number(n));const controls:Record<string,ReturnType<typeof this.fb.nonNullable.control<string>>>={};
   for(const f of actions[Number(n)].fields) controls[f]=this.fb.nonNullable.control(f==='active'||f==='assigned'?'true':'',Validators.required);
   this.form=this.fb.nonNullable.group(controls);}
 async execute(){if(this.form.invalid)return;this.busy.set(true);this.error.set('');this.notice.set('');
  try{const a=actions[this.selected()];const raw=this.form.getRawValue();let path=a.path;
    for(const k of ['location','area','user']) if(raw[k]) path=path.replace('{'+k+'}',raw[k]);
    const body:Record<string,unknown>={}; for(const [k,v] of Object.entries(raw)) if(!['location','area','user'].includes(k)) body[k]=['latitude','longitude','averageServiceMinutes'].includes(k)?Number(v):k==='active'?v==='true':v;
    const result= a.method==='POST'?await this.api.post(path,body):await this.api.put(path,'assigned' in raw?raw['assigned']==='true':body);
    this.notice.set(result && typeof result==='object' && 'key' in result?'Camera registered. Save this device key now: '+String(result.key):'Operation completed.');
    await this.load();
  }catch(e){this.error.set(message(e));}finally{this.busy.set(false);}}
 async count(id:string){if(this.counts.invalid)return;try{await this.api.post('locations/areas/'+id+'/staff',this.counts.getRawValue());this.notice.set('Queue updated.');}catch(e){this.error.set(message(e));}}
 async duration(id:string){if(this.durations.invalid)return;try{await this.api.put('areas/'+id+'/duration',this.durations.getRawValue().minutes);this.notice.set('Duration updated.');}catch(e){this.error.set(message(e));}}
 async rate(id:string){if(this.rates.invalid)return;try{await this.api.put('areas/'+id+'/departure-rate',this.rates.getRawValue().rate);this.notice.set('Departure rate updated.');}catch(e){this.error.set(message(e));}}
 async counter(id:string,c:Counter){try{await this.api.put('areas/'+id+'/counters/'+c.id,!c.active);await this.load();}catch(e){this.error.set(message(e));}}
 format(value:unknown){return value===null||value===undefined?'—':typeof value==='object'?JSON.stringify(value):String(value);}
 async records(tab:string){try{const rows=await this.api.get<unknown>('admin/'+tab);this.tab.set(tab);this.recordRows.set(Array.isArray(rows)?rows:[]);
   if(tab==='reports')this.reports.set(rows as {id:string;count:number;status:string}[]);
   if(tab==='users')this.users.set(rows as {id:string;displayName:string;email:string}[]);}catch(e){this.error.set(message(e));}}
 async disable(id:string,disabled:boolean){try{await this.api.put('admin/users/'+id+'/disabled',disabled);this.notice.set('User access updated.');}catch(e){this.error.set(message(e));}}
 async archive(id:string){if(!confirm('Archive this location and its service areas?'))return;try{await this.api.delete('admin/locations/'+id);this.notice.set('Location archived.');await this.load();}catch(e){this.error.set(message(e));}}
 async predictions(id:string){try{this.predictionArea.set(id);this.predictionRows.set(await this.api.get('areas/'+id+'/predictions'));}catch(e){this.error.set(message(e));}}
 async record(id:string){if(this.actual.invalid)return;try{await this.api.put('predictions/'+id+'/actual',this.actual.getRawValue().minutes);this.notice.set('Actual wait recorded.');}catch(e){this.error.set(message(e));}}
 async moderate(id:string,status:string){try{await this.api.put('admin/reports/'+id,status);await this.records('reports');}catch(e){this.error.set(message(e));}}
}
