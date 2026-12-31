"""Astra original single metadata policy authority for synthetic clipboard/capture reducers.
No native state or storage. Reference namespace shared across adapters.
"""
from dataclasses import replace
import oracle as clip
import recording_index as media
class Catalog:
 def __init__(self,settings=media.Settings(),grants=()):
  self._media=media.Index(settings,grants)
  self._clip=clip.History();self._times={};self._bindings={};self._highwater=0
 @property
 def settings(self):return self._media.settings
 @property
 def clipboard(self):return clip.detach_history(self._clip)
 def captures(self,**kw):return self._media.search(**kw)
 def _prune(self,now):
  s=self.settings;minimum=now-s.retention_seconds*1000
  rows=[]
  for x in self._clip.entries:
   rows.append((self._times.get(x.object_ref,0),"clipboard",x.object_ref,x.bytes,x.kind is clip.Kind.IMAGE,x))
  for k,x in self._media._refs.items():
   rows.append((x.captured_ms,"media",x.reference,media.cost(x),x.kind is media.Kind.SCREENSHOT,(k,x)))
  rows.sort(key=lambda r:(r[0],r[1],r[2]),reverse=True)
  retained_clip=[];retained_media={};total=images=count=0
  for t,kind,ref,n,isimage,value in rows:
   if t<minimum or count>=s.max_entries or n>s.max_bytes-total or (isimage and images>=s.max_images):continue
   total+=n;count+=1;images+=int(isimage)
   if kind=="clipboard":retained_clip.append(value)
   else:k,x=value;retained_media[k]=x
  self._clip=clip.History(tuple(retained_clip),self._clip.sequence)
  self._media._refs=retained_media
  self._times={x.object_ref:self._times[x.object_ref] for x in retained_clip}
 def configure(self,desired,expected,now):
  if not media.exact_int(now,1) or now<self._highwater:return "held_clock"
  r=self._media.update_settings(desired,expected,now)
  if r=="saved":self._highwater=now;self._prune(now)
  return r
 def capture(self,event,current,now):
  if type(event) is not clip.Capture:return "denied"
  try:
   x=clip.detach_item(event.item)
   e=clip.Capture(x,event.privacy,event.native_receipt_verified,event.sequence,event.equivalent_to,event.equivalence_verified)
  except (AttributeError,ValueError):return "denied"
  # A6: oracle.capture is a pure detached evaluation. Validate current
  # privacy, native receipt, enabled setting, sequence and prior history
  # BEFORE shared handle/capacity lookups. A denied/stale capture has no
  # clock, retention or reservation effect and cannot disclose namespace.
  _,admission=clip.capture(self._clip,e,current,self.settings.enabled)
  if admission not in ("captured","duplicate","held_reference_conflict"):return admission
  if not media.exact_int(now,1) or now<max(self._highwater,self._media.highwater):return "held_clock"
  # Valid held observations are time evidence, not a capture/effect. Prune
  # only retained metadata; lifetime bindings must never be freed here.
  self._highwater=now;self._media.highwater=now
  self._media._prune(now);self._prune(now)
  if admission=="held_reference_conflict":return admission
  identity=("clipboard",x.kind,x.digest,x.bytes,x.icon_ref,x.thumbnail_ref)
  bound=self._bindings.get(x.object_ref)
  if bound is not None and bound!=identity:return "held_reference_conflict"
  if x.object_ref in self._media._bindings or any(p.reference==x.object_ref for p in self._media._pending.values()):return "held_reference_conflict"
  if bound is None and len(self._bindings)>=media.MAX_BINDINGS:return "held_reference_capacity"
  # Reevaluate the detached capture against retained history; a previous
  # expired object cannot provide an equivalent canonical reference.
  result,outcome=clip.capture(self._clip,e,current,self.settings.enabled)
  if outcome in ("captured","duplicate"):
   self._bindings[x.object_ref]=identity
   # Exact equivalent object dedup keeps old canonical ref.
   self._clip=result;self._times[result.entries[0].object_ref]=now
   self._highwater=now;self._prune(now)
   return outcome if result.entries[0].object_ref in self._times else "metadata_limit"
  return outcome
 def observe(self,event):
  o=media.detached(event,media.Observation,media.valid_observation)
  if o is None:return "held_invalid"
  held=self._media._advance_observation_clock(o,self._highwater)
  if held is not None:return held
  self._highwater=self._media.highwater
  self._prune(self._highwater)
  identity=("media",)+media.key(o)
  bound=self._bindings.get(o.reference)
  if bound is not None and bound!=identity:return "held_reference_conflict"
  if bound is None and len(self._bindings)>=media.MAX_BINDINGS:return "held_reference_capacity"
  outcome=self._media._observe_admitted(o)
  if self._media._bindings.get(o.reference)==media.key(o):
   self._bindings[o.reference]=identity
  self._prune(self._highwater)
  if outcome=="reference_ready":
   return outcome if media.key(o) in self._media._refs else "metadata_limit"
  return outcome
 def persistence_plan(self):
  plan=self._media.persistence_plan()
  if plan["requested"]:plan["records"]=len(self._clip.entries)+len(self._media._refs)
  return plan
