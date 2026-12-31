"""Per-user profile store. UI only receives names, selections and opaque IDs."""
import os,sys,json,uuid,re,hashlib,math,base64,ctypes,subprocess
from pathlib import Path
from copy import deepcopy
HOME=Path(os.environ['LOCALAPPDATA'])/'PodStation Public'
FILE=HOME/'podcasts.json'
def read():
    return json.loads(FILE.read_text(encoding="utf-8-sig")) if FILE.exists() else {"ui":"sv","shows":{}}
def save(cfg):
    HOME.mkdir(exist_ok=True,parents=True)
    tmp=HOME/(uuid.uuid4().hex+'.tmp')
    tmp.write_text(json.dumps(cfg,ensure_ascii=False,indent=2),encoding="utf8")
    os.replace(tmp,FILE)
class ValidationError(ValueError):pass
def check(test,sv,en):
    if not test:raise ValidationError(en if EN else sv)
EN=False
def protect(value):
    class Blob(ctypes.Structure):_fields_=[("n",ctypes.c_ulong),("p",ctypes.c_void_p)]
    mem=ctypes.create_string_buffer(value.encode())
    src=Blob(len(mem)-1,ctypes.addressof(mem));out=Blob()
    try:
        if not ctypes.windll.crypt32.CryptProtectData(ctypes.byref(src),None,None,None,None,1,ctypes.byref(out)):raise OSError()
        return base64.b64encode(ctypes.string_at(out.p,out.n)).decode()
    finally:
        ctypes.memset(mem,0,len(mem))
        if out.p:ctypes.windll.kernel32.LocalFree(ctypes.c_void_p(out.p))
def clients(q,old):
    import engine as e
    creds={}
    for key in ('auphonic','buzzsprout'):
        token=q.get(key,'').strip()
        if token:
            check(token.isascii() and all(32<ord(c)<127 for c in token),'Kontrollera API-nyckeln.','Check your API key.')
            creds[key]=dict(protected=protect(token),encoding='utf-8',entropy='none')
        else:
            check(key in old,'Fyll i båda API-nycklarna.','Enter both API keys.')
            creds[key]=old[key]
    ap=e.Api('auphonic.com','Bearer '+e.read_credential(creds['auphonic']))
    bs=e.Api('www.buzzsprout.com','Token token='+e.read_credential(creds['buzzsprout']))
    return ap,bs,creds
def asset(path,part):
    import av
    path=Path(path).resolve()
    check(path.is_file() and path.suffix.lower()=='.mp3' and 0<path.stat().st_size<=20*1024**2,'Välj lokala MP3-vinjetter, högst 20 MB.','Choose local MP3 files up to 20 MB.')
    with av.open(str(path)) as c:
        stream=c.streams.audio[0];rate=stream.codec_context.sample_rate
        samples=sum(x.samples for x in c.decode(stream))
    sha=hashlib.sha256(path.read_bytes()).hexdigest()
    check(samples/rate>=float(part['offset'])+(3 if part['type']=='intro' else 2) and samples/rate<=30,'Kontrollera vinjettens längd och överlapp.','Check the jingle length and overlap.')
    return dict(assetPath=str(path),assetSha256=sha,assetSize=path.stat().st_size,assetRate=rate,assetSamples=samples,assetSeconds=samples/rate,externalName=part['input_file'],externalService=part['service'],driveId='local',driveRevision=sha)
def build_profile(q,ap,bs,creds,old):
    import engine as e
    uid=q['preset'];bid=int(q['buzz'])
    check(re.fullmatch('[a-zA-Z0-9]{22}',uid) and bid>0,'Välj podd och preset.','Select a show and a preset.')
    shows=bs.call('GET','/api/podcasts')
    show=next((x for x in shows if int(x['id'])==bid),None)
    check(show and (not old or old['buzz']==bid),'Skapa en ny profil för en annan Buzzsprout-podd.','Create a new profile for a different Buzzsprout show.')
    user=ap.call('GET','/api/user.json')['data']
    p=ap.call('GET','/api/preset/'+uid+'.json')['data']
    check(not p.get("webhook") and not p.get("speech_recognition"),"Välj ett preset utan webhook och extern transkribering.","Select a preset without webhooks or external transcription.")
    outs=p.get('output_files') or []
    check(user.get('user_id') and p.get('uuid')==uid and len(outs)==1 and outs[0].get('format')=='mp3' and not outs[0].get('split_on_chapters') and not p.get('is_multitrack'),'Välj ett enspårigt preset med en MP3-fil.','Choose a single-track preset producing one MP3.')
    parts=p.get('multi_input_files') or []
    check([x['type'] for x in parts] in ([],['intro','outro']),'Använd ett preset utan vinjetter eller med intro och outro.','Use a preset without jingles or with an intro and outro.')
    tracks=[];assets={}
    for x in parts:
        k=x['type']
        check(isinstance(x.get('input_file'),str) and isinstance(x.get('service'),str) and x.get('backforeground')=='foreground' and type(x.get('offset')) in (int,float) and 0<=x['offset']<=30,'Kontrollera vinjetterna i Auphonic.','Check the jingle sources in Auphonic.')
        assets[k]=asset(q[k],x)
        tracks.append(dict(type=k,id='poddstation-'+k,offset=x['offset'],backforeground='foreground'))
    profile=dict(preset=uid,auphonicUserId=str(user['user_id']),buzzPodId=bid,tracks=tracks,assets=assets,output=e.Real.output_settings(outs[0]))
    return dict(buzz=bid,remote=show['title'],account=q['account'].strip() or 'Auphonic',presetName=p['preset_name'],preset=uid,profile=profile,**creds)
def handle(q):
    global EN
    cfg=read();shows=cfg['shows'];EN=q.get('ui',cfg['ui'])=='en'
    cmd=q['cmd'];key=q.get('key','');old=shows.get(key,{})
    if cmd=='language':
        cfg['ui']='en' if q.get('newUI')=='en' else 'sv';save(cfg);return {}
    if cmd=='connect':
        from runtime_paths import editor_shell
        email=q['email'].strip().lower()
        check(re.fullmatch(r'[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}',email),'Kontrollera e-postadressen.','Check your email address.')
        private=HOME.parent/'PodStation Public Auth'
        check(not (private/'connection.dpapi').exists(),'ChatGPT är redan anslutet.','ChatGPT is already connected.')
        r=subprocess.run([editor_shell(),'-NoProfile','-File',str(Path(__file__).with_name('redaktor.ps1')),'-Action','Authorize'],env=dict(os.environ,PODSTATION_EMAIL=email),capture_output=True,creationflags=0x08000000,timeout=360)
        check(not r.returncode,'Inloggningen kunde inte verifieras.','Sign-in could not be verified.')
        return {}
    if cmd=='discover':
        ap,bs,_=clients(q,old)
        pods=bs.call("GET","/api/podcasts")
        presets=ap.call("GET","/api/presets.json")['data']
        return dict(pods={str(x['id']):x['title'] for x in pods},presets={x['uuid']:x['preset_name'] for x in presets})
    check(cmd=='save' and (not key or key in shows),'Okänd profil.','Unknown profile.')
    name=q['name'].strip()
    check(0<len(name)<=90 and not any(c in name for c in '\r\n·'),'Ange ett poddnamn utan mittpunkt.','Enter a podcast name without a middle dot.')
    check(not any(k!=key and v['name'].casefold()==name.casefold() for k,v in shows.items()),'Namnet används redan.','That name is already in use.')
    if cmd=="save":
        ap,bs,creds=clients(q,old)
        item=build_profile(q,ap,bs,creds,old)
        key=key or 'P'+str(item['buzz'])
        check(old or (key not in shows),'Podden finns redan. Redigera den befintliga profilen.','Show already exists. Edit the existing profile.')
        if old and item['profile']!=old['profile']:
            for file in (HOME/'Avsnitt').glob('*/jobb.json'):
                j=json.loads(file.read_text('utf-8-sig'))
                check(j['pod']!=key or j.get('stage')==7,'Slutför pågående avsnitt innan du byter preset.','Finish the current episode before changing presets.')
    item.update(name=name,language='en' if q.get('language')=='en' else 'sv',rules=q['rules'].strip()[:6000])
    shows[key]=item;save(cfg);return {'key':key}
if __name__=='__main__':
    try:out=handle(json.loads(sys.stdin.buffer.readline().decode('utf-8-sig')))
    except ValidationError as exc:out={'error':str(exc)}
    except Exception:out={'error':'Check API keys, files and connection. Nothing was saved.' if EN else 'Kontrollera API-nycklar, filer och anslutning. Inget sparades.'}
    print(json.dumps(out,ensure_ascii=True))

