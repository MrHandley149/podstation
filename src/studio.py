import engine as e,subprocess
from runtime_paths import system_shell
from types import SimpleNamespace
def provision():
    home=e.DATA/'Avsnitt'
    if not home.exists():
        script=r"""$env:PSModulePath=$PSHOME+'\Modules'; $ErrorActionPreference='Stop'
$p=Join-Path $env:LOCALAPPDATA 'PodStation Public/Avsnitt'
New-Item -ItemType Directory -Path $p | Out-Null
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
$a=Get-Acl -LiteralPath $p
$a.SetAccessRuleProtection($true,$false)
$a.SetOwner($sid)
$a.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
Set-Acl -LiteralPath $p -AclObject $a"""
        subprocess.run([system_shell(),'-NoProfile','-Command',script],check=True,creationflags=0x08000000)
    e.require_private_directory(home)
def preflight(pod,src,account=None,preset=None):
    duration=e.probe(src)
    if duration<40:e.fail('Inspelningen behöver minst 40 sekunder för säker reklamkontroll.')
    b=e.Real(SimpleNamespace(data=dict(pod=pod,duration=duration,account=account or pod,presetKey=preset or pod)),lambda _:None)
    seconds=b.auphonic_balance(False)
    buzz=b.buzz_balance(False)
    return b.budget,seconds,buzz
import sys,json,re,os
from pathlib import Path
def emit(**data):print(json.dumps(data,ensure_ascii=True),flush=True)
def handle(q):
    pod=q['pod']
    if pod not in e.PODS:e.fail('Välj en podd.')
    account=q.get("account",pod)
    preset=q.get("preset",pod)
    if account not in e.PODS or preset not in e.PODS:e.fail("Välj Auphonic-konto och preset.")
    suffix=e.file_suffix(q.get("suffix","").strip())
    demo=q.get('demo') is True
    mode='fixture' if demo else 'real'
    action=q['action']
    if action in ('preview','start'):
        src=Path(q['path']).resolve(strict=True)
        if not demo:
            h=e.digest(src)
            key=e.hashlib.sha256((pod+h).encode()).hexdigest()[:16]
            state=e.DATA/'Avsnitt'/key/'jobb.json'
            if state.exists():
                existing=e.load(state)
                if existing['sourceSha256']!=h or existing['pod']!=pod or existing['mode']!='real':e.fail('Fel inspelning i sparat avsnitt.')
                if existing.get('published'):e.fail('Den här inspelningen är redan publicerad.')
                if action=='preview':
                    emit(info='Inspelningen finns redan i '+e.PODS[pod][0]+'. '+existing['title'],budget={'existing':key})
                    return
                if q.get('budget')!={'existing':key}:e.fail('Inspelningen finns redan. Välj filen igen för att öppna jobbet.')
                return handle(dict(action='resume',pod=pod,id=key))
            if action=='start' and q.get('budget',{}).get('existing'):e.fail('Det sparade avsnittet saknas. Ingen ny produktion startades.')

        if demo:budget,a,b={'auphonicSeconds':180,'buzzSeconds':90},600,600
        else:
            budget,a,b=preflight(pod,src,account,preset)
            budget=dict(budget,source=h)
        if a<budget['auphonicSeconds'] or b<budget['buzzSeconds']:e.fail('Den inkluderade tiden räcker inte för inspelningen.')
        if action=='preview':
            emit(info=f"Auphonic {int(a//60)} min kvar · Buzzsprout {int(b//60)} min kvar",budget=budget)
            return
        if budget!=q['budget']:e.fail('Ljudets längd eller profilen ändrades. Välj filen igen.')
        if not demo:
            budget.pop("source")
            provision()
            emit(status="Kontrollerar abonnemang och spärr för extrakrediter i bakgrunden…",step=-1)
            e.check_plan()
            if e.digest(src)!=h:e.fail("Filen ändrades under kontrollen. Välj den igen.")
        j=e.new_job(mode,pod,src,q['name'],budget['auphonicSeconds'],budget,account,preset,suffix)
    else:
        if not re.fullmatch('[a-f0-9]{16}',q['id']):e.fail('Ogiltigt avsnitt.')
        j=e.Job(e.DATA/('fixture-jobs' if demo else 'Avsnitt')/q['id'])
    if j.data['pod']!=pod or j.data['mode']!=mode or j.data['id']!=j.path.name:e.fail('Fel podd eller avsnitt.')
    if j.data.get('published'):e.fail('Avsnittet är redan publicerat.')
    if action in ('start','resume'):
        emit(id=j.path.name,step=j.data["stage"],episode=j.data["title"])
        prev=None
        def event(k,v):
            nonlocal prev
            if k=='stage':prev=None;emit(status=e.STEPS[v],step=v)
            if k=='progress' and v=='transcribe':prev=None;emit(status='Transkriberar slutfilen',step=8);return
            if k=='progress' and v is not None and int(v)!=prev:
                prev=int(v);emit(percent=prev)
        e.run_job(j,event)
        emit(test=j.data['title'].startswith('TEKNIKPROV'),editor=j.data['editor'],saved=j.data.get('selectedTitle'),description=j.data.get('savedDescription'))
    elif action in ('save','publish'):
        def apply():
            d=j.data
            if d.get('uncertain') or d.get('stage')!=7 or d.get('pod')!=pod or d.get('mode')!=mode or d.get('published') or not d.get('private') or not d.get('media'):e.fail('Utkastet är inte redo.')
            if q['title'] not in d['editor']['titlar']:e.fail('Välj en av titlarna.')
            api=(e.Fixture if demo else e.Real)(j,lambda _:None)
            if action=='save':api.save_draft(('TEST – ' if d['title'].startswith('TEKNIKPROV') else '')+q['title'],q['text'])
            elif demo or q.get('confirmed')!=j.path.name or d['title'].startswith('TEKNIKPROV'):e.fail('Provet kan inte publiceras.')
            else:api.publish(q['title'],q['text'])
        e.locked_job(j,apply)
        emit(status='Utkastet är sparat.' if action=='save' else 'Publicerat.')
def wait_for_usage(code,message):
    emit(usage=code,status=message)
    if sys.stdin.buffer.readline().strip()!=b"continue":
        e.fail("Kontrollen avbröts. Ingen text skickades.")
if __name__=='__main__':
    e.usage_prompt=wait_for_usage
    try:handle(json.loads(sys.stdin.buffer.readline().decode('utf-8-sig')))
    except (e.Stop,e.CheckError,e.BudgetError) as ex:emit(error=str(ex));sys.exit(1)
    except Exception as ex:emit(error='Arbetet stannade. Kontrollera filen och anslutningen. '+type(ex).__name__);sys.exit(1)







