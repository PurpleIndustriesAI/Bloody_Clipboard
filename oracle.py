"""Independent executable synthetic policy oracle, not Blood execution or native clipboard."""
from dataclasses import dataclass
from enum import Enum
import re
class Kind(Enum):
    TEXT="text"; IMAGE="image"; FILE="file_reference"; RECORDING="recording_reference"
class Privacy(Enum):
    PUBLIC="ordinary"; SENSITIVE="sensitive"; UNKNOWN="unknown"
LIMIT={Kind.TEXT:1000,Kind.IMAGE:500,Kind.FILE:500,Kind.RECORDING:500}
BYTES={Kind.TEXT:262144,Kind.IMAGE:16777216,Kind.FILE:8192,Kind.RECORDING:8192}
TOTAL=268435456
@dataclass(frozen=True,slots=True)
class Item:
    kind:Kind
    digest:str
    object_ref:str
    bytes:int
    icon_ref:str=""
    thumbnail_ref:str=""
@dataclass(frozen=True,slots=True)
class Capture:
    item:Item
    privacy:Privacy
    native_receipt_verified:bool
    sequence:int
    equivalent_to:str=""
    equivalence_verified:bool=False
@dataclass(frozen=True,slots=True)
class History:
    entries:tuple=()
    sequence:int=0
def opaque(x,required=False):
    return type(x) is str and re.fullmatch(r"[A-Za-z0-9_-]{1,128}" if required else r"[A-Za-z0-9_-]{0,128}",x) is not None
def valid(item):
    return type(item) is Item and type(item.kind) is Kind and type(item.digest) is str and re.fullmatch(r"[0-9a-f]{64}",item.digest) is not None and opaque(item.object_ref,True) and opaque(item.icon_ref) and opaque(item.thumbnail_ref) and type(item.bytes) is int and 0<item.bytes<=BYTES[item.kind]
def epoch(n):return type(n) is int and 0<=n<2**64
def detach_item(item):
    if type(item) is not Item:raise ValueError("item")
    try:
        # Exact slotted type, each slot copied once before any validation.
        k,d,ref,n,icon,thumb=item.kind,item.digest,item.object_ref,item.bytes,item.icon_ref,item.thumbnail_ref
    except AttributeError:raise ValueError("item") from None
    x=Item(k,d,ref,n,icon,thumb)
    if not valid(x):raise ValueError("item")
    return x
def detach_history(h):
    if type(h) is not History:raise ValueError("history")
    try:entries,seq=h.entries,h.sequence
    except AttributeError:raise ValueError("history") from None
    if type(entries) is not tuple or len(entries)>sum(LIMIT.values()) or not epoch(seq):raise ValueError("history")
    return History(tuple(detach_item(x) for x in entries),seq)
def capture(history,event,current,enabled):
    try:h=detach_history(history)
    except ValueError:return None,"denied"
    if type(event) is not Capture or enabled is not True:return h,"denied"
    try:
        item,privacy,verified,seq,equivalent,equiv_verified=event.item,event.privacy,event.native_receipt_verified,event.sequence,event.equivalent_to,event.equivalence_verified
    except AttributeError:return h,"denied"
    if privacy is not Privacy.PUBLIC or verified is not True or type(equiv_verified) is not bool or not opaque(equivalent):return h,"denied"
    if not epoch(current) or not epoch(seq) or seq!=current or seq<=h.sequence:return h,"stale"
    try:item=detach_item(item)
    except ValueError:return h,"oversize"
    counts={k:0 for k in Kind};seen=set();refs={};prior_bytes=0
    for x in h.entries:
        key=(x.kind,x.digest);counts[x.kind]+=1;prior_bytes+=x.bytes
        if key in seen or x.object_ref in refs or counts[x.kind]>LIMIT[x.kind] or prior_bytes>TOTAL:return h,"denied"
        seen.add(key);refs[x.object_ref]=x
    same=next((x for x in h.entries if x.kind is item.kind and x.digest==item.digest),None)
    existing=refs.get(item.object_ref)
    # An opaque object handle denotes exactly one retained content/metadata binding.
    if existing is not None and existing!=item:return h,"held_reference_conflict"
    if same is not None:
        if same==item:
            selected=same
        elif item.object_ref!=same.object_ref and item.bytes==same.bytes and equiv_verified and equivalent==same.object_ref and existing is None:
            # Verified equivalent object: preserve the old canonical handle; adapter
            # owns safe cleanup of the redundant incoming object, never this reducer.
            selected=same
        else:return h,"held_reference_conflict"
    else:
        if equivalent or equiv_verified:return h,"held_reference_conflict"
        selected=item
    result=[selected];count=1;total=selected.bytes
    for x in h.entries:
        if x.kind is selected.kind and x.digest==selected.digest:continue
        if x.bytes<=TOTAL-total and (x.kind is not selected.kind or count<LIMIT[selected.kind]):
            result.append(x);total+=x.bytes
            if x.kind is selected.kind:count+=1
    return History(tuple(result),seq),"duplicate" if same is not None else "captured"
