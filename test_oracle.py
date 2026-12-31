import unittest,hashlib
from oracle import *
def item(k,i,n=10,**kw):
    return Item(k,hashlib.sha256(str(i).encode()).hexdigest(),"obj_"+k.value+"_"+str(i),n,**kw)
def event(k,i,seq=None,n=10,privacy=Privacy.PUBLIC,verified=True,**kw):
    return Capture(item(k,i,n,**kw),privacy,verified,i if seq is None else seq)
def adding(h,c):return capture(h,c,c.sequence,True)
class Test(unittest.TestCase):
    def test_duplicate(self):
        h,_=adding(History(),event(Kind.TEXT,1));h,r=adding(h,event(Kind.TEXT,1,2));self.assertEqual((len(h.entries),r),(1,"duplicate"))
    def test_kind_scope(self):
        h,_=adding(History(),event(Kind.TEXT,1));h,_=adding(h,event(Kind.IMAGE,1,2));self.assertEqual(len(h.entries),2)
    def test_sensitive_unknown(self):
        for p in (Privacy.SENSITIVE,Privacy.UNKNOWN):self.assertEqual(adding(History(),event(Kind.IMAGE,1,privacy=p))[1],"denied")
    def test_unverified(self):self.assertEqual(adding(History(),event(Kind.TEXT,1,verified=False))[1],"denied")
    def test_paused(self):self.assertEqual(capture(History(),event(Kind.TEXT,1),1,False)[1],"denied")
    def test_stale(self):self.assertEqual(capture(History(),event(Kind.TEXT,1),2,True)[1],"stale")
    def test_older_seq(self):
        h,_=adding(History(),event(Kind.TEXT,2));self.assertEqual(adding(h,event(Kind.TEXT,1)),(h,"stale"))
    def test_limits(self):
        h=History(tuple(item(Kind.IMAGE,i) for i in range(500))+tuple(item(Kind.TEXT,i) for i in range(1000)),2000)
        h,r=adding(h,event(Kind.IMAGE,3000,3000));self.assertEqual(r,"captured");self.assertEqual(sum(x.kind is Kind.IMAGE for x in h.entries),500);self.assertEqual(sum(x.kind is Kind.TEXT for x in h.entries),1000)
    def test_total_bytes(self):
        h=History(tuple(item(Kind.IMAGE,i,BYTES[Kind.IMAGE]) for i in range(16)),20);h,_=adding(h,event(Kind.IMAGE,30,n=BYTES[Kind.IMAGE]));self.assertEqual(sum(x.bytes for x in h.entries),TOTAL)
    def test_recording_no_blob(self):self.assertEqual(adding(History(),event(Kind.RECORDING,1,n=10**9))[1],"oversize")
    def test_file_icon_thumbnail_opaque(self):
        h,r=adding(History(),event(Kind.FILE,1,icon_ref="ico1",thumbnail_ref="thumb1"));self.assertEqual(r,"captured");self.assertEqual(h.entries[0].thumbnail_ref,"thumb1")
    def test_paths_not_metadata(self):
        for s in ("../../secret","C:\\private","/home/private","https://x"):self.assertEqual(adding(History(),event(Kind.FILE,1,icon_ref=s))[1],"oversize")
    def test_malformed_digest_and_bool_bytes(self):
        for i in (Item(Kind.TEXT,"z"*64,"ok",10),Item(Kind.TEXT,"a"*64,"ok",True)):
            self.assertEqual(adding(History(),Capture(i,Privacy.PUBLIC,True,1))[1],"oversize")
    def test_corrupt_prior(self):
        i=item(Kind.TEXT,1);h=History((i,i),1);self.assertEqual(adding(h,event(Kind.TEXT,2)),(h,"denied"))
    def test_reused_sequence(self):
        h,_=adding(History(),event(Kind.TEXT,1));self.assertEqual(adding(h,event(Kind.IMAGE,1)),(h,"stale"))
