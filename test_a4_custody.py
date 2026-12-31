"""A4 synthetic exact red/green retention and pending handle controls."""
import unittest
from dataclasses import replace
from unittest.mock import patch
import oracle as c
import recording_index as m
from unified_catalog import Catalog
from test_oracle import event,item
from test_recording_index import obs,settings
G=(m.Grant(m.Provider.STEAM,'root',1,True),)
class A4(unittest.TestCase):
 def test_pending_advances_unified_retention(self):
  cat=Catalog(settings(retention_seconds=60,persist=True),G)
  self.assertEqual(cat.capture(event(c.Kind.TEXT,1),1,500),'captured')
  self.assertEqual(cat.observe(obs(observed_ms=70000,mtime_ms=70000,captured_ms=70000)),'observed_pending')
  self.assertEqual(cat.clipboard.entries,())
  self.assertEqual(cat.persistence_plan()['records'],0)
 def test_pending_replacement_cannot_reassign_old_handle(self):
  i=m.Index(settings(),G)
  self.assertEqual(i.observe(obs(reference='handle-a')),'observed_pending')
  self.assertEqual(i.observe(obs(reference='handle-b',observed_ms=1100)),'observed_pending')
  self.assertEqual(i.observe(obs(reference='handle-a',identity='foreign',observed_ms=1200)),'held_reference_conflict')
  self.assertEqual(i.observe(obs(reference='handle-a',identity='foreign',observed_ms=1450)),'held_reference_conflict')
  self.assertEqual(i.search(),())
 def test_pending_settings_clear_and_eviction_preserve_identity(self):
  i=m.Index(settings(),G)
  i.observe(obs(reference='first'))
  self.assertEqual(i.update_settings(replace(i.settings,revision=1),0,1100),'saved')
  self.assertEqual(i.observe(obs(reference='first',identity='foreign',observed_ms=1200)),'held_reference_conflict')
  for n in range(129):
   self.assertEqual(i.observe(obs(reference=f'handle{n}',identity=f'key{n}',observed_ms=1300+n)),'observed_pending')
  self.assertEqual(len(i.pending),128)
  self.assertEqual(i.observe(obs(reference='handle0',identity='foreign',observed_ms=1600)),'held_reference_conflict')
 def test_unified_pending_replacement_blocks_clipboard(self):
  cat=Catalog(settings(),G)
  cat.observe(obs(reference='handle-a'));cat.observe(obs(reference='handle-b',observed_ms=1100))
  x=replace(item(c.Kind.TEXT,1),object_ref='handle-a')
  self.assertEqual(cat.capture(c.Capture(x,c.Privacy.PUBLIC,True,1),1,1200),'held_reference_conflict')
  self.assertEqual(cat.clipboard.entries,())
 def test_bounded_pending_capacity_and_existing_exact_completion(self):
  with patch.object(m,'MAX_BINDINGS',2):
   i=m.Index(settings(),G)
   self.assertEqual(i.observe(obs(reference='a')),'observed_pending')
   self.assertEqual(i.observe(obs(reference='b',identity='key-b',observed_ms=1100)),'observed_pending')
   self.assertEqual(i.observe(obs(reference='c',identity='key-c',observed_ms=1200)),'held_reference_capacity')
   self.assertEqual(i.observe(obs(reference='a',observed_ms=1250)),'reference_ready')
   self.assertEqual(len(i.search()),1)
   cat=Catalog(settings(),G)
   cat.capture(event(c.Kind.TEXT,1),1,500);cat.observe(obs(reference='a'))
   self.assertEqual(cat.observe(obs(reference='b',identity='key-b',observed_ms=1100)),'held_reference_capacity')
   self.assertEqual(cat.observe(obs(reference='a',observed_ms=1250)),'reference_ready')
 def test_invalid_scope_does_not_prune_but_valid_held_time_does(self):
  cat=Catalog(settings(retention_seconds=60),G)
  cat.capture(event(c.Kind.TEXT,1),1,500)
  self.assertEqual(cat.observe(obs(observed_ms=70000,mtime_ms=70000,captured_ms=70000,privacy_clear=False)),'held_scope')
  self.assertEqual(len(cat.clipboard.entries),1)
  self.assertEqual(cat.observe(obs(observed_ms=70000,mtime_ms=70000,captured_ms=70000,original_bytes=0)),'held_empty')
  self.assertEqual(cat.clipboard.entries,())
if __name__=='__main__':unittest.main()
