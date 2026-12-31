"""Astra original reference-only Steam/Medal capture adapter specification.
Synthetic executable reducer. No filesystem, clipboard, media or network operations.
"""
from dataclasses import dataclass, replace
from enum import Enum
import re
class Provider(Enum): STEAM="steam"; MEDAL="medal"
class Kind(Enum): SCREENSHOT="screenshot"; CLIP="clip"; RECORDING="recording"
class Event(Enum): CHANGE="change"; RENAME="rename"; MISSING="missing"
class TimeBasis(Enum): PROVIDER="provider"; FILE_MTIME="file_mtime"
MAX_BINDINGS=20000
def exact_int(v,lo=0,hi=2**63-1):return type(v) is int and lo<=v<=hi
def token(v,empty=False):return type(v) is str and re.fullmatch(r"[A-Za-z0-9_-]{0,128}" if empty else r"[A-Za-z0-9_-]{1,128}",v) is not None
@dataclass(frozen=True,slots=True)
class Settings:
 revision:int=0
 retention_seconds:int=30*86400
 persist:bool=False
 start_on_login:bool=False
 tray_visible:bool=True
 max_bytes:int=256*1024*1024
 max_images:int=500
 max_entries:int=2500
 enabled:bool=False
@dataclass(frozen=True,slots=True)
class Grant:
 provider:Provider
 root_ref:str
 revision:int
 owner_opt_in:bool
@dataclass(frozen=True,slots=True)
class Observation:
 provider:Provider
 root_ref:str
 grant_revision:int
 identity:str
 generation:str
 reference:str
 kind:Kind
 game_ref:str
 event:Event
 observed_ms:int
 mtime_ms:int
 captured_ms:int
 time_basis:TimeBasis
 original_bytes:int
 stable_native:bool
 privacy_clear:bool
@dataclass(frozen=True,slots=True)
class Reference:
 provider:Provider
 root_ref:str
 identity:str
 generation:str
 reference:str
 kind:Kind
 game_ref:str
 captured_ms:int
 time_basis:TimeBasis
 original_bytes:int
 observed_ms:int
 mtime_ms:int
 status:str="ready"

def valid_settings(s):
 return type(s) is Settings and exact_int(s.revision) and exact_int(s.retention_seconds,60,365*86400) and exact_int(s.max_bytes,256,1024*1024*1024) and exact_int(s.max_images,0,10000) and exact_int(s.max_entries,1,20000) and s.max_images<=s.max_entries and all(type(x) is bool for x in (s.persist,s.start_on_login,s.tray_visible,s.enabled)) and (not s.start_on_login or s.persist)
def valid_grant(g):
 return type(g) is Grant and type(g.provider) is Provider and token(g.root_ref) and exact_int(g.revision,1) and type(g.owner_opt_in) is bool
def valid_observation(o):
 return type(o) is Observation and type(o.provider) is Provider and type(o.kind) is Kind and type(o.event) is Event and type(o.time_basis) is TimeBasis and all(token(x) for x in (o.root_ref,o.identity,o.generation,o.reference)) and token(o.game_ref,True) and exact_int(o.grant_revision,1) and exact_int(o.observed_ms,1) and exact_int(o.mtime_ms,1) and exact_int(o.captured_ms,1) and o.captured_ms<=o.observed_ms and o.mtime_ms<=o.observed_ms and (o.time_basis is not TimeBasis.FILE_MTIME or o.captured_ms==o.mtime_ms) and exact_int(o.original_bytes,0) and all(type(x) is bool for x in (o.stable_native,o.privacy_clear))
def key(o):return(o.provider,o.root_ref,o.identity,o.generation)
def fingerprint(o):return(o.reference,o.kind,o.game_ref,o.mtime_ms,o.captured_ms,o.time_basis,o.original_bytes)
def cost(r):return 160+sum(len(x.encode("ascii")) for x in (r.root_ref,r.identity,r.generation,r.reference,r.game_ref))
def detached(value,cls,validator):
 if type(value) is not cls:return None
 try:
  # Frozen slots can still be mutated by a caller. Own a separate record.
  copied=replace(value)
  return copied if validator(copied) else None
 except (AttributeError,TypeError,ValueError):return None

class Index:
 def __init__(self,settings=Settings(),grants=()):
  settings=detached(settings,Settings,valid_settings)
  if settings is None or type(grants) is not tuple or len(grants)>32:raise ValueError("invalid settings")
  gs=tuple(detached(g,Grant,valid_grant) for g in grants)
  if any(g is None for g in gs):raise ValueError("invalid grant")
  self._settings=settings;self._grants={(g.provider,g.root_ref):g for g in gs}
  if len(self._grants)!=len(gs):raise ValueError("duplicate root")
  self._pending={};self._refs={};self._bindings={};self.highwater=0
 @property
 def settings(self):return replace(self._settings)
 @property
 def grants(self):return {k:replace(v) for k,v in self._grants.items()}
 @property
 def pending(self):return {k:replace(v) for k,v in self._pending.items()}
 @property
 def refs(self):return {k:replace(v) for k,v in self._refs.items()}
 def update_settings(self,desired,expected,now):
  desired=detached(desired,Settings,valid_settings)
  if desired is None or not exact_int(expected) or expected!=self._settings.revision or desired.revision!=expected+1 or not exact_int(now,1) or now<self.highwater:return "held_revision"
  self._settings=desired;self.highwater=now;self._pending.clear();self._prune(now);return "saved"
 def _prune(self,now):
  minimum=now-self._settings.retention_seconds*1000
  ordered=sorted(self._refs.values(),key=lambda r:(r.captured_ms,r.observed_ms,r.provider.value,r.root_ref,r.identity,r.generation),reverse=True)
  exact={};images=total=0
  for r in ordered:
   if r.captured_ms<minimum or len(exact)>=self._settings.max_entries or total+cost(r)>self._settings.max_bytes:continue
   if r.kind is Kind.SCREENSHOT:
    if images>=self._settings.max_images:continue
    images+=1
   exact[key(r)]=r;total+=cost(r)
  self._refs=exact
 def _advance_observation_clock(self,o,minimum=0):
  # Shared admission for an already detached, validated observation. No
  # handle reservation before exact current scope and monotonic time.
  g=self._grants.get((o.provider,o.root_ref))
  if not self._settings.enabled or g is None or not g.owner_opt_in or g.revision!=o.grant_revision or not o.privacy_clear:return "held_scope"
  if o.observed_ms<max(self.highwater,minimum):return "held_clock"
  self.highwater=o.observed_ms;self._prune(self.highwater)
  return None
 def observe(self,o):
  o=detached(o,Observation,valid_observation)
  if o is None:return "held_invalid"
  held=self._advance_observation_clock(o)
  if held is not None:return held
  return self._observe_admitted(o)
 def _observe_admitted(self,o):
  k=key(o);prior=self._refs.get(k)
  bound=self._bindings.get(o.reference)
  if bound is not None and bound!=k:return "held_reference_conflict"
  if any(p.reference==o.reference and pk!=k for pk,p in self._pending.items()):return "held_reference_conflict"
  if o.event is Event.MISSING:
   self._pending.pop(k,None)
   if prior is None or prior.reference!=o.reference or o.observed_ms<prior.observed_ms:return "held_missing"
   self._refs[k]=Reference(prior.provider,prior.root_ref,prior.identity,prior.generation,prior.reference,prior.kind,prior.game_ref,prior.captured_ms,prior.time_basis,prior.original_bytes,o.observed_ms,prior.mtime_ms,"missing")
   return "reference_missing"
  if o.original_bytes==0:return "held_empty"
  if prior is not None and prior.status=="missing" and o.event is not Event.RENAME:return "held_missing_identity"
  if prior is not None and prior.reference!=o.reference and o.event is not Event.RENAME:return "held_rename_required"
  if o.event is Event.RENAME and (prior is None or prior.reference==o.reference or (prior.kind,prior.game_ref,prior.captured_ms,prior.time_basis,prior.original_bytes,prior.mtime_ms)!=(o.kind,o.game_ref,o.captured_ms,o.time_basis,o.original_bytes,o.mtime_ms)):return "held_rename_identity"
  if prior is not None and prior.reference==o.reference and prior.status=="ready":
   if (prior.kind,prior.game_ref,prior.captured_ms,prior.time_basis,prior.original_bytes,prior.mtime_ms)==(o.kind,o.game_ref,o.captured_ms,o.time_basis,o.original_bytes,o.mtime_ms):return "duplicate"
   # Existing file generation may not be rewritten into a new capture.
   return "held_generation_changed"
  previous=self._pending.get(k)
  if previous is None or previous.event is not o.event or fingerprint(previous)!=fingerprint(o):
   # A granted, accepted pending observation reserves its opaque handle.
   # Pending replacement, eviction or settings clear cannot reassign it.
   if bound is None and len(self._bindings)>=MAX_BINDINGS:return "held_reference_capacity"
   self._bindings[o.reference]=k
   self._pending[k]=o
   if len(self._pending)>128:self._pending.pop(next(iter(self._pending)))
   return "observed_pending"
  if o.observed_ms-previous.observed_ms<250 or not o.stable_native:return "observed_pending"
  if bound is None and len(self._bindings)>=MAX_BINDINGS:return "held_reference_capacity"
  self._pending.pop(k,None)
  self._bindings[o.reference]=k
  self._refs[k]=Reference(o.provider,o.root_ref,o.identity,o.generation,o.reference,o.kind,o.game_ref,o.captured_ms,o.time_basis,o.original_bytes,o.observed_ms,o.mtime_ms)
  self._prune(o.observed_ms)
  return "reference_ready" if k in self._refs else "metadata_limit"
 def search(self,provider=None,kind=None,game_ref=None,from_ms=0,to_ms=2**63-1):
  if (provider is not None and type(provider) is not Provider) or (kind is not None and type(kind) is not Kind) or (game_ref is not None and not token(game_ref,True)) or not exact_int(from_ms) or not exact_int(to_ms) or to_ms<from_ms:return ()
  return tuple(sorted((replace(r) for r in self._refs.values() if (provider is None or r.provider is provider) and (kind is None or r.kind is kind) and (game_ref is None or r.game_ref==game_ref) and from_ms<=r.captured_ms<=to_ms),key=lambda r:(-r.captured_ms,r.provider.value,r.identity,r.generation)))
 def persistence_plan(self):
  # Actual encryption/restart is native; no serialization or bytes here.
  return {"requested":self._settings.persist,"start_on_login":self._settings.start_on_login,"tray_visible":self._settings.tray_visible,"native_persistence_verified":False,"records":len(self._refs) if self._settings.persist else 0}
