import unittest
from dataclasses import replace
from recording_index import *
def settings(**kw):return replace(Settings(enabled=True),**kw)
def obs(**kw):return replace(Observation(Provider.STEAM,"root",1,"file","gen","ref",Kind.SCREENSHOT,"game",Event.CHANGE,1000,900,900,TimeBasis.FILE_MTIME,5000000,True,True),**kw)
class Test(unittest.TestCase):
 def make(self,s=None):return Index(s or settings(),(Grant(Provider.STEAM,"root",1,True),Grant(Provider.MEDAL,"medalroot",2,True)))
 def ready(self,i,o=None):
  o=o or obs();self.assertEqual(i.observe(o),"observed_pending");self.assertEqual(i.observe(replace(o,observed_ms=o.observed_ms+250)),"reference_ready")
 def test_immediate_pending_then_stable(self):
  i=self.make();self.ready(i);self.assertEqual(len(i.search()),1)
 def test_notification_dedup(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(observed_ms=1300)),"duplicate");self.assertEqual(len(i.search()),1)
 def test_stability_size_drift(self):
  i=self.make();self.assertEqual(i.observe(obs()),"observed_pending");self.assertEqual(i.observe(obs(original_bytes=6000000,observed_ms=1300)),"observed_pending");self.assertEqual(i.observe(obs(original_bytes=6000000,observed_ms=1550)),"reference_ready")
 def test_no_native_complete(self):
  i=self.make();i.observe(obs(stable_native=False));self.assertEqual(i.observe(obs(stable_native=False,observed_ms=1500)),"observed_pending");self.assertFalse(i.search())
 def test_opt_in(self):
  i=self.make(settings(enabled=False));self.assertEqual(i.observe(obs()),"held_scope")
 def test_root_and_revision(self):
  i=self.make();self.assertEqual(i.observe(obs(root_ref="other")),"held_scope");self.assertEqual(i.observe(obs(grant_revision=2)),"held_scope")
 def test_privacy(self):
  i=self.make();self.assertEqual(i.observe(obs(privacy_clear=False)),"held_scope")
 def test_rename_exact_identity(self):
  i=self.make();self.ready(i);o=obs(reference="newref",event=Event.RENAME,observed_ms=1500);self.ready(i,o);self.assertEqual(i.search()[0].reference,"newref")
 def test_false_rename(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(reference="other",event=Event.RENAME,original_bytes=77,observed_ms=1500)),"held_rename_identity")
 def test_unwitnessed_rename(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(reference="other",observed_ms=1500)),"held_rename_required")
 def test_missing_no_deletion(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(event=Event.MISSING,observed_ms=1500)),"reference_missing");self.assertEqual(i.search()[0].status,"missing")
 def test_large_recording_only_metadata(self):
  i=self.make();o=obs(provider=Provider.MEDAL,root_ref="medalroot",grant_revision=2,kind=Kind.RECORDING,original_bytes=10**12);self.ready(i,o);self.assertLess(cost(i.search()[0]),8192);self.assertEqual(i.search()[0].original_bytes,10**12)
 def test_game_and_time(self):
  i=self.make();self.ready(i);self.assertEqual(len(i.search(game_ref="game",from_ms=900,to_ms=900)),1);self.assertFalse(i.search(game_ref="wrong"));self.assertFalse(i.search(from_ms=901))
 def test_invalid_time_basis(self):
  i=self.make();self.assertEqual(i.observe(obs(captured_ms=899)),"held_invalid")
 def test_expiry_settings_revision(self):
  i=self.make(settings(retention_seconds=60));self.ready(i)
  self.assertEqual(i.update_settings(replace(i.settings,revision=1),99,70000),"held_revision")
  self.assertEqual(i.update_settings(replace(i.settings,revision=1),0,70000),"saved");self.assertFalse(i.search())
 def test_meta_limit(self):
  i=self.make(settings(max_images=0));o=obs();i.observe(o);self.assertEqual(i.observe(replace(o,observed_ms=1250)),"metadata_limit")
 def test_persist_not_native(self):
  i=self.make(settings(persist=True,start_on_login=True));self.ready(i);self.assertEqual(i.persistence_plan(),{"requested":True,"start_on_login":True,"tray_visible":True,"native_persistence_verified":False,"records":1})
 def test_no_auto_start_without_persist(self):
  with self.assertRaises(ValueError):self.make(settings(start_on_login=True))
 def test_clock_rollback(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(observed_ms=1100)),"held_clock")
 def test_raw_paths_refused(self):
  i=self.make();self.assertEqual(i.observe(obs(reference="../temp")),"held_invalid")
 def test_generation_rewrite_held(self):
  i=self.make();self.ready(i);self.assertEqual(i.observe(obs(original_bytes=7,observed_ms=1500)),"held_generation_changed")
 def test_pending_limit(self):
  i=self.make()
  for n in range(130):i.observe(obs(identity="f"+str(n),reference="r"+str(n),observed_ms=1000+n))
  self.assertEqual(len(i.pending),128)
