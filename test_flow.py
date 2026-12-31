from pathlib import Path
import tempfile,unittest,sys,contextlib,io
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).resolve().parent/'src'))
import os,wave
scratch=tempfile.TemporaryDirectory()
os.environ['LOCALAPPDATA']=scratch.name
import studio as s
e=s.e
e.PODS.update({k:('Example',int(k[1:]),'Example','Example','example') for k in ('P101','P102')})
audio=Path(scratch.name)/'synthetic.wav'
with wave.open(str(audio),'wb') as w:
 w.setparams((1,2,44100,0,'NONE',''))
 w.writeframes(bytes(44100*2*3))
audio.with_name("kort.wav").write_bytes(audio.read_bytes()+b"0")
class Tests(unittest.TestCase):
 def setUp(self):
    tmp=tempfile.TemporaryDirectory()
    self.addCleanup(tmp.cleanup)
    e.DATA=Path(tmp.name)
    self.q=dict(action='start',pod='P101',name='Sommar',demo=True,path=str(audio),budget=dict(auphonicSeconds=180,buzzSeconds=90))
    self.log=[]
    p=patch.object(s,'emit',lambda **d:self.log.append(d));p.start();self.addCleanup(p.stop)
    p=patch.object(e.Api,'call',side_effect=AssertionError('Network forbidden'));p.start();self.addCleanup(p.stop)
    s.handle(self.q)
    self.j=e.Job(next((e.DATA/'fixture-jobs').iterdir()))
    self.q.update(id=self.j.path.name,title=self.j.data['editor']['titlar'][0],text='Ändrad text')
 def test_resume_save(self):
    self.assertEqual(self.j.data['stage'],7)
    self.assertEqual(len(self.j.data['editor']['titlar']),3)
    s.handle(self.q|dict(action='save'))
    s.handle(self.q|dict(action='resume'))
    self.assertEqual(self.log[-1]['description'],'Ändrad text')
    self.assertTrue(self.j.data['private'])
 def test_duplicate(self):
    s.handle(self.q)
    self.assertEqual(e.Job(self.j.path).data['draft'],self.j.data['draft'])
 def test_wrong_pod(self):
    with self.assertRaises(e.Stop):s.handle(self.q|dict(action='resume',pod='P102'))
 def test_unknown_title(self):
    with self.assertRaises(e.Stop):s.handle(self.q|dict(action='save',title='Fel'))
 def test_uncertain(self):
    self.j.mark('Test')
    with self.assertRaises(e.Stop):s.handle(self.q|dict(action='resume'))
 def test_publish_block(self):
    with self.assertRaises(e.Stop):s.handle(self.q|dict(action='publish',confirmed=self.j.path.name))
 def test_private_guard(self):
    b=object.__new__(e.Real);b.j=self.j
    with self.assertRaises(e.Stop):b.draft_readback(dict(id=self.j.data['draft'],private=False))
 def test_mock_publish(self):
    b=object.__new__(e.Real);b.j=self.j;b.base='/api/101/episodes'
    item=dict(id=self.j.data['draft'],private=True)
    ops=[]
    def call(method,url,body=None):
        self.assertEqual(url,b.base+'/'+item['id'])
        ops.append(method)
        if body:item.update(body)
        return item.copy()
    b.bs=s.SimpleNamespace(call=call)
    b.publish(self.q['title'],self.q['text'])
    self.assertEqual(ops,['GET','PATCH','GET','GET','PATCH','GET'])
    self.assertTrue(self.j.data['published'])
    with self.assertRaises(e.Stop):b.publish(self.q['title'],self.q['text'])
 def test_existing(self):
    src=Path(self.q['path'])
    h=e.digest(src)
    ident=e.hashlib.sha256(('P102'+h).encode()).hexdigest()[:16]
    j=e.Job(e.DATA/'Avsnitt'/ident,dict(mode='real',title='Prov',pod='P102',sourceSha256=h,id=ident))
    q=dict(action='preview',pod='P102',path=str(src))
    s.handle(q)
    self.assertEqual(self.log[-1]['budget'],dict(existing=ident))
    with patch.object(e,'run_job',side_effect=e.Stop('resume')) as r:
        with self.assertRaisesRegex(e.Stop,'resume'):s.handle(q|dict(action='start',budget=dict(existing=ident)))
        self.assertEqual(r.call_count,1)
 def test_file_swapped(self):
    with patch.object(s,'preflight',return_value=(dict(auphonicSeconds=180,buzzSeconds=90),500,500)):
        q=dict(action='preview',pod='P102',path=self.q['path'])
        s.handle(q)
        with self.assertRaisesRegex(e.Stop,'ändrades'):s.handle(q|dict(action='start',path=str(Path(self.q['path']).with_name('kort.wav')),budget=self.log[-1]['budget']))
 def test_low_balance(self):
    with patch.object(s,'preflight',return_value=(dict(auphonicSeconds=180,buzzSeconds=90),179,500)):
        with self.assertRaisesRegex(e.Stop,'räcker inte'):s.handle(dict(action='preview',pod='P102',path=self.q['path']))
 def test_technical(self):
    b=object.__new__(e.Real);b.j=self.j;self.j.data['title']='TEKNIKPROV – syntetiskt ljud'
    with self.assertRaisesRegex(e.Stop,'Teknikprov'):b.publish('Titel','Text')
class ProductionChecks(unittest.TestCase):
 def setUp(self):
    from types import SimpleNamespace
    self.b=object.__new__(e.Real)
    self.b.j=SimpleNamespace(data=dict(auphonic="production",id="sample"))
    self.b.preset_id="preset"
    self.p=dict(uuid="production",preset="preset",metadata=dict(title="Poddstation sample"),output_files=[dict(format="mp3")])
    self.b.details=lambda:self.p
    self.b.expected_output=lambda:self.b.output_settings(dict(format="mp3"))
    self.b.a=lambda method,path:[]
 def test_distinct_ids(self):
    self.assertIs(self.b.check_output(),self.p)
 def test_invalid_identity(self):
    for k in ("uuid","preset"):
        with patch.dict(self.p,{k:"different"}),self.assertRaises(e.Stop):self.b.check_output()
 def test_external_routes(self):
    for k in ("webhook","speech_recognition","outgoing_services"):
        with patch.dict(self.p,{k:True}),self.assertRaises(e.Stop):self.b.check_output()
 def test_nested_service(self):
    self.p['output_files'][0]['outgoing_services']=['route']
    with self.assertRaises(e.Stop):self.b.check_output()
if __name__=='__main__':unittest.main()
