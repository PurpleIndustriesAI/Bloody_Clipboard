import unittest
from dataclasses import replace
import oracle as c
import recording_index as m
from test_oracle import item,event,adding
from test_recording_index import obs,settings
from unified_catalog import Catalog
class Custody(unittest.TestCase):
 def test_original_input_alias(self):
  i=item(c.Kind.TEXT,1);h,r=adding(c.History(),c.Capture(i,c.Privacy.PUBLIC,True,1))
  object.__setattr__(i,"object_ref","/fictional/untrusted")
  self.assertEqual(r,"captured");self.assertNotEqual(h.entries[0].object_ref,i.object_ref)
 def test_retained_prior_detached(self):
  h,_=adding(c.History(),event(c.Kind.TEXT,1));h2,_=adding(h,event(c.Kind.IMAGE,2))
  object.__setattr__(h.entries[0],"object_ref","bad/path")
  self.assertFalse(any(x.object_ref=="bad/path" for x in h2.entries))
 def test_original_object_collision(self):
  h,_=adding(c.History(),event(c.Kind.TEXT,1))
  x=replace(item(c.Kind.IMAGE,2),object_ref=h.entries[0].object_ref)
  h2,r=adding(h,c.Capture(x,c.Privacy.PUBLIC,True,2))
  self.assertEqual((h2,r),(h,"held_reference_conflict"))
 def test_original_empty_capture(self):
  self.assertEqual(c.capture(c.History(),object.__new__(c.Capture),1,True),(c.History(),"denied"))
 def test_empty_item_and_history(self):
  self.assertEqual(adding(c.History(),c.Capture(object.__new__(c.Item),c.Privacy.PUBLIC,True,1))[1],"oversize")
  self.assertEqual(c.capture(object.__new__(c.History),event(c.Kind.TEXT,1),1,True),(None,"denied"))
 def test_equivalent_only_explicit(self):
  h,_=adding(c.History(),event(c.Kind.TEXT,1));old=h.entries[0];x=replace(old,object_ref="different")
  self.assertEqual(adding(h,c.Capture(x,c.Privacy.PUBLIC,True,2))[1],"held_reference_conflict")
  h2,r=adding(h,c.Capture(x,c.Privacy.PUBLIC,True,2,old.object_ref,True))
  self.assertEqual((h2.entries,r),((old,),"duplicate"))
 def test_same_ref_metadata_conflict(self):
  h,_=adding(c.History(),event(c.Kind.TEXT,1));x=replace(h.entries[0],thumbnail_ref="changed")
  self.assertEqual(adding(h,c.Capture(x,c.Privacy.PUBLIC,True,2))[1],"held_reference_conflict")
 def index(self):
  s=settings();g=m.Grant(m.Provider.STEAM,"root",1,True);return m.Index(s,(g,)),s,g
 def test_settings_and_grant_detached(self):
  i,s,g=self.index();object.__setattr__(s,"enabled",False);object.__setattr__(g,"owner_opt_in",False)
  self.assertEqual(i.observe(obs()),"observed_pending")
  exposed=i.settings;object.__setattr__(exposed,"enabled",False)
  self.assertTrue(i.settings.enabled)
 def test_observation_pending_detached(self):
  i,_,_=self.index();o=obs();i.observe(o);object.__setattr__(o,"reference","changed")
  self.assertEqual(i.observe(obs(observed_ms=1250)),"reference_ready")
  got=i.search()[0];object.__setattr__(got,"reference","/bad");self.assertEqual(i.search()[0].reference,"ref")
 def test_malformed_observation_and_settings(self):
  i,_,_=self.index();self.assertEqual(i.observe(object.__new__(m.Observation)),"held_invalid")
  self.assertEqual(i.update_settings(object.__new__(m.Settings),0,1000),"held_revision")
 def test_pending_and_ready_ref_identity(self):
  i,_,_=self.index();i.observe(obs())
  self.assertEqual(i.observe(obs(identity="other",observed_ms=1100)),"held_reference_conflict")
  self.assertEqual(i.observe(obs(observed_ms=1250)),"reference_ready")
  self.assertEqual(i.observe(obs(identity="other",observed_ms=1300)),"held_reference_conflict")
 def test_reference_tombstone_after_rename(self):
  i,_,_=self.index();i.observe(obs());i.observe(obs(observed_ms=1250))
  a=obs(reference="new",event=m.Event.RENAME,observed_ms=1500);i.observe(a);i.observe(replace(a,observed_ms=1750))
  self.assertEqual(i.observe(obs(identity="other",observed_ms=2000)),"held_reference_conflict")
 def test_unified_cross_adapter_identity(self):
  cat=Catalog(settings(),(m.Grant(m.Provider.STEAM,"root",1,True),))
  x=replace(item(c.Kind.TEXT,1),object_ref="ref")
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,1),1,500),"captured")
  self.assertEqual(cat.observe(obs()),"held_reference_conflict")
 def test_unified_pending_blocks_clip(self):
  cat=Catalog(settings(),(m.Grant(m.Provider.STEAM,"root",1,True),));cat.observe(obs())
  x=replace(item(c.Kind.TEXT,1),object_ref="ref")
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,1),1,1100),"held_reference_conflict")
 def test_unified_shared_cap_and_retention(self):
  cat=Catalog(settings(max_entries=1,max_images=1,retention_seconds=60),(m.Grant(m.Provider.STEAM,"root",1,True),))
  self.assertEqual(cat.capture(event(c.Kind.TEXT,1),1,500),"captured")
  cat.observe(obs());self.assertEqual(cat.observe(obs(observed_ms=1250)),"reference_ready")
  self.assertEqual(len(cat.clipboard.entries)+len(cat.captures()),1)
  self.assertEqual(cat.configure(replace(cat.settings,revision=1),0,70000),"saved")
  self.assertEqual(len(cat.clipboard.entries)+len(cat.captures()),0)
 def test_unified_persist_one_settings(self):
  cat=Catalog(settings(persist=True),());self.assertEqual(cat.capture(event(c.Kind.TEXT,1),1,500),"captured")
  self.assertEqual(cat.persistence_plan()["records"],1);self.assertFalse(cat.persistence_plan()["native_persistence_verified"])

 def test_media_evicted_handle_still_bound(self):
  cat=Catalog(settings(max_images=0),(m.Grant(m.Provider.STEAM,"root",1,True),))
  cat.observe(obs());self.assertEqual(cat.observe(obs(observed_ms=1250)),"metadata_limit")
  x=replace(item(c.Kind.TEXT,1),object_ref="ref")
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,1),1,1500),"held_reference_conflict")
