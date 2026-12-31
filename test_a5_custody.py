"""Synthetic scoped clock/admission ordering regressions, no native effects."""
import unittest
from dataclasses import replace
from unittest.mock import patch
import oracle as c
import recording_index as m
from unified_catalog import Catalog
from test_oracle import event
from test_recording_index import obs,settings
G=(m.Grant(m.Provider.STEAM,'root',1,True),)

class A5(unittest.TestCase):
 def fixture(self):
  cat=Catalog(settings(retention_seconds=60,persist=True),G)
  self.assertEqual(cat.capture(event(c.Kind.TEXT,1),1,500),'captured')
  return cat,cat.clipboard.entries[0].object_ref
 def later(self,**kw):
  return obs(**dict(observed_ms=70000,mtime_ms=70000,captured_ms=70000,**kw))
 def test_exact_cross_catalog_conflict_prunes(self):
  cat,ref=self.fixture()
  self.assertEqual(cat.observe(self.later(reference=ref)),'held_reference_conflict')
  self.assertEqual(cat.clipboard.entries,())
  self.assertEqual(cat.persistence_plan()['records'],0)
  self.assertIn(ref,cat._bindings);self.assertNotIn(ref,cat._media._bindings)
  self.assertEqual(cat._highwater,70000)
 def test_exact_capacity_holds_but_prunes(self):
  with patch.object(m,'MAX_BINDINGS',1):
   cat,ref=self.fixture()
   self.assertEqual(cat.observe(self.later()),'held_reference_capacity')
   self.assertEqual(cat.clipboard.entries,())
   self.assertEqual(cat.persistence_plan()['records'],0)
   self.assertEqual(set(cat._bindings),{ref});self.assertEqual(cat._media._bindings,{})
 def test_denied_scope_before_conflict(self):
  cat,ref=self.fixture()
  for changes in ({'privacy_clear':False},{'grant_revision':2},{'root_ref':'other'}):
   self.assertEqual(cat.observe(self.later(reference=ref,**changes)),'held_scope')
   self.assertEqual(len(cat.clipboard.entries),1)
   self.assertEqual(cat._highwater,500)
   self.assertEqual(cat._media._bindings,{})
 def test_denied_scope_before_capacity(self):
  with patch.object(m,'MAX_BINDINGS',1):
   cat,ref=self.fixture()
   self.assertEqual(cat.observe(self.later(privacy_clear=False)),'held_scope')
   self.assertEqual(cat._highwater,500);self.assertEqual(len(cat.clipboard.entries),1)
   self.assertEqual(set(cat._bindings),{ref})
 def test_invalid_and_stale_do_not_prune_or_reserve(self):
  cat,ref=self.fixture()
  self.assertEqual(cat.observe(replace(self.later(reference=ref),observed_ms=True)),'held_invalid')
  self.assertEqual(cat.observe(obs(reference=ref,observed_ms=499,mtime_ms=499,captured_ms=499)),'held_clock')
  self.assertEqual(cat._highwater,500);self.assertEqual(len(cat.clipboard.entries),1)
  self.assertEqual(cat._media._bindings,{})
 def test_after_valid_held_time_lower_capture_rejected(self):
  cat,ref=self.fixture()
  self.assertEqual(cat.observe(self.later(reference=ref)),'held_reference_conflict')
  self.assertEqual(cat.capture(event(c.Kind.TEXT,2),2,600),'held_clock')
  self.assertEqual(cat.observe(obs(observed_ms=600,mtime_ms=600,captured_ms=600)),'held_clock')
  self.assertEqual(cat.clipboard.entries,())
 def test_existing_exact_pending_completion_after_capacity(self):
  with patch.object(m,'MAX_BINDINGS',2):
   cat,ref=self.fixture()
   self.assertEqual(cat.observe(obs(reference='first')),'observed_pending')
   self.assertEqual(cat.observe(self.later(reference='second',identity='other')),'held_reference_capacity')
   self.assertEqual(cat.observe(obs(reference='first',observed_ms=70001)),'metadata_limit')
   self.assertEqual(set(cat._bindings),{ref,'first'})
if __name__=='__main__':unittest.main()
