"""Astra A6: symmetric detached clipboard admission, privacy before shared holds."""
import unittest
from dataclasses import replace
from unittest.mock import patch
import oracle as c
import recording_index as m
from unified_catalog import Catalog
from test_oracle import item,event
from test_recording_index import obs,settings
G=(m.Grant(m.Provider.STEAM,'root',1,True),)

class A6(unittest.TestCase):
 def media(self):
  cat=Catalog(settings(retention_seconds=60,persist=True),G)
  self.assertEqual(cat.observe(obs(reference='held-media')),'observed_pending')
  return cat
 def fixture(self):
  cat=Catalog(settings(retention_seconds=60,persist=True),G)
  self.assertEqual(cat.capture(event(c.Kind.TEXT,1),1,500),'captured')
  self.assertEqual(cat.observe(obs(reference='held-media')),'observed_pending')
  return cat,cat.clipboard.entries[0].object_ref
 def snapshot(self,cat):
  return (cat.clipboard,cat.captures(),dict(cat._bindings),dict(cat._media._bindings),cat._media.pending,
          cat._highwater,cat._media.highwater,cat.persistence_plan())
 def test_exact_denied_scope_before_media_conflict(self):
  for privacy,verified,seq,current,expected in ((c.Privacy.SENSITIVE,True,1,1,'denied'),(c.Privacy.UNKNOWN,True,1,1,'denied'),(c.Privacy.PUBLIC,False,1,1,'denied'),(c.Privacy.PUBLIC,True,1,2,'stale')):
   with self.subTest(privacy=privacy,verified=verified,seq=seq,current=current):
    cat=self.media();x=replace(item(c.Kind.TEXT,1),object_ref='held-media');before=self.snapshot(cat)
    self.assertEqual(cat.capture(c.Capture(x,privacy,verified,seq),current,70000),expected)
    self.assertEqual(self.snapshot(cat),before)
 def test_exact_denied_scope_before_capacity(self):
  with patch.object(m,'MAX_BINDINGS',1):
   cat=self.media();before=self.snapshot(cat)
   for e,expected in ((c.Capture(item(c.Kind.TEXT,1),c.Privacy.SENSITIVE,True,1),'denied'),
                      (c.Capture(item(c.Kind.TEXT,1),c.Privacy.PUBLIC,False,1),'denied'),
                      (c.Capture(item(c.Kind.TEXT,1),c.Privacy.PUBLIC,True,1),'stale')):
    self.assertEqual(cat.capture(e,2,70000),expected);self.assertEqual(self.snapshot(cat),before)
 def test_exact_valid_held_clip_advances_and_prunes(self):
  cat,ref=self.fixture();x=replace(item(c.Kind.TEXT,2),object_ref='held-media')
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,2),2,70000),'held_reference_conflict')
  self.assertEqual(cat.clipboard.entries,());self.assertEqual(cat._highwater,70000);self.assertEqual(cat._media.highwater,70000)
  self.assertEqual(set(cat._bindings),{ref,'held-media'});self.assertEqual(cat.persistence_plan()['records'],0)
  self.assertEqual(cat.capture(event(c.Kind.TEXT,3),3,600),'held_clock')
 def test_valid_held_capacity_advances_no_new_binding(self):
  with patch.object(m,'MAX_BINDINGS',2):
   cat,ref=self.fixture()
   self.assertEqual(cat.capture(event(c.Kind.TEXT,2),2,70000),'held_reference_capacity')
   self.assertEqual(cat.clipboard.entries,());self.assertEqual(cat._highwater,70000)
   self.assertEqual(set(cat._bindings),{ref,'held-media'})
   # Original exact bound handle can be captured again when fresh and valid.
   self.assertEqual(cat.capture(c.Capture(item(c.Kind.TEXT,1),c.Privacy.PUBLIC,True,3),3,70001),'captured')
 def test_disabled_malformed_and_stale_clock_no_state_change(self):
  cat,ref=self.fixture();cat.configure(replace(cat.settings,revision=1,enabled=False),0,1200);before=self.snapshot(cat)
  x=replace(item(c.Kind.TEXT,2),object_ref='held-media')
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,2),2,70000),'denied');self.assertEqual(self.snapshot(cat),before)
  cat,ref=self.fixture();before=self.snapshot(cat)
  self.assertEqual(cat.capture(object.__new__(c.Capture),2,70000),'denied');self.assertEqual(self.snapshot(cat),before)
  self.assertEqual(cat.capture(event(c.Kind.TEXT,2),2,999),'held_clock');self.assertEqual(self.snapshot(cat),before)
 def test_valid_held_prunes_both_retained_types(self):
  cat,ref=self.fixture()
  self.assertEqual(cat.observe(obs(reference='held-media',observed_ms=1250)),'reference_ready')
  self.assertEqual(cat.persistence_plan()['records'],2)
  x=replace(item(c.Kind.TEXT,2),object_ref='held-media')
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,2),2,70000),'held_reference_conflict')
  self.assertEqual(cat.clipboard.entries,());self.assertEqual(cat.captures(),())
  self.assertEqual(cat.persistence_plan()['records'],0)
  self.assertEqual(set(cat._bindings),{ref,'held-media'});self.assertEqual(cat._media._bindings['held-media'],m.key(obs(reference='held-media')))
 def test_valid_ordinary_and_media_clock_parity(self):
  cat,ref=self.fixture()
  self.assertEqual(cat.capture(event(c.Kind.IMAGE,2),2,70000),'captured')
  self.assertEqual(cat.clipboard.entries[0].kind,c.Kind.IMAGE);self.assertEqual(len(cat.clipboard.entries),1)
  self.assertEqual(cat._media.highwater,70000);self.assertEqual(cat._highwater,70000)
  self.assertEqual(cat.observe(obs(observed_ms=69000,mtime_ms=69000,captured_ms=69000)),'held_clock')
  self.assertIn(ref,cat._bindings)

if __name__=='__main__':unittest.main()
