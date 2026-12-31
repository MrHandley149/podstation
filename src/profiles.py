"""Verified immutable owner-source profile. No credentials, network or job-specific IDs."""
from pathlib import Path
import hashlib, json, math, av
from datetime import datetime, timezone
from cost_gate import identity, BudgetError
PROFILES={}
def sha(p):
    with open(p,"rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical_digest(value):
    return hashlib.sha256(json.dumps(value,sort_keys=True,ensure_ascii=False,separators=(",",":")).encode()).hexdigest()
from catalogue import read as settings
CUSTOM={k:v for k,v in settings()["shows"].items() if k.startswith("P")}
PROFILES.update({k:v["profile"] for k,v in CUSTOM.items()})
def selection(pod,account=None,preset=None):
    from copy import deepcopy
    account=pod if account is None else account
    preset=pod if preset is None else preset
    if any(k not in PROFILES for k in (pod,account,preset)):raise BudgetError("Okänd profil.")
    if any(k in CUSTOM for k in (pod,account,preset)) and not pod==account==preset:raise BudgetError("Kontot och preset måste tillhöra vald profil.")
    p=deepcopy(PROFILES[preset])
    p["buzzPodId"]=PROFILES[pod]["buzzPodId"]
    p["auphonicUserId"]=PROFILES[account]["auphonicUserId"]
    return p

def signature(track,asset):
    return identity(dict(type=track["type"],offset=track["offset"],input_file=asset["externalName"],service=asset["externalService"]))

def profile_for(pod,account=None,preset=None):
    if pod not in PROFILES:raise BudgetError("Poddens egna intro/outro är inte lokalt verifierade. Inget ljud skickas.")
    p=selection(pod,account,preset)
    for asset in p["assets"].values():
        f=Path(asset["assetPath"])
        if not f.is_file() or f.stat().st_size!=asset["assetSize"] or sha(f)!=asset["assetSha256"]:raise BudgetError("Poddens verifierade vinjett har ändrats eller saknas.")
        with av.open(str(f)) as c:
            stream=c.streams.audio[0];rate=stream.codec_context.sample_rate;samples=sum(x.samples for x in c.decode(stream))
        if rate!=asset["assetRate"] or samples!=asset["assetSamples"] or abs(samples/rate-asset["assetSeconds"])>.001:raise BudgetError("Vinjettens verifierade avkodade längd avviker.")
        if sha(f)!=asset["assetSha256"]:raise BudgetError("Vinjett ändrades under kontrollen.")
    return p|{"profileSha256":canonical_digest(p)}
def bounds(pod,seconds,parts,profile,paid=False,account=None,preset=None):
    if type(seconds) not in (int,float) or not math.isfinite(seconds) or seconds<0:raise BudgetError("Råinspelningens längd är ogiltig.")
    if profile.get("profileSha256")!=canonical_digest(selection(pod,account,preset)):raise BudgetError("Poddprofilen avviker.")
    expected=profile["tracks"]
    if not isinstance(parts,list) or len(parts)!=len(expected):raise BudgetError("Presetens intro/outro avviker från poddprofilen.")
    for x,d in zip(parts,expected):
        asset=profile["assets"][d["type"]]
        expected_sig=signature(d,asset)
        if any(x.get(k)!=d[k] for k in ("type","offset","backforeground")) or identity(x)!=expected_sig or x.get("input_file")!=asset["externalName"] or x.get("service")!=asset["externalService"]:raise BudgetError("Presetens vinjett eller mix avviker från poddprofilen.")
        n=x.get("input_length")
        if n is not None and (type(n) not in (int,float) or not math.isfinite(n) or abs(n-asset["assetSeconds"])>.05):raise BudgetError("Auphonic anger en annan vinjettlängd.")
    total=sum(asset["assetSeconds"] for asset in profile["assets"].values())
    # Owner-retained programme upper bound, not an assumption about ad duration.
    return {"auphonicSeconds":math.ceil(max(180,seconds+total)),
            "buzzSeconds":math.ceil(seconds+total+sum(t["offset"] for t in expected)+(2 if paid else 62)),
            "introOutroSeconds":total,"profileSha256":profile["profileSha256"],"currentPartsVerified":False}
def start_consent(pod,source,size,seconds,budget,profile):
    if type(size) is not int or size<=0 or type(budget.get("auphonicSeconds")) is not int or type(budget.get("buzzSeconds")) is not int or budget["profileSha256"]!=profile["profileSha256"]:raise BudgetError("Startens käll- och kostnadsgräns saknas.")
    return {"pod":pod,"preset":profile["preset"],"auphonicUserId":profile["auphonicUserId"],"buzzPodId":profile["buzzPodId"],"sourceSha256":source,"sourceSize":size,"rawSeconds":seconds,"profileSha256":profile["profileSha256"],"auphonicSeconds":budget["auphonicSeconds"],"buzzSeconds":budget["buzzSeconds"],
         "privateAudioToAuphonicAndBuzzsprout":True,"transcriptToLockedChatGPTEditor":True,"extraSpendAllowed":False,"publicationAllowed":False,"approvedAt":datetime.now(timezone.utc).isoformat()}
def verify_source(job,profile,probe,*,original_required=True):
    j=job.data;src=Path(j["source"]);raw=job.path/"raw.flac";a=j.get("ownerStartConsent",{});budget=j.get("approvedBudget",{})
    checks={"pod":j["pod"],"preset":profile["preset"],"auphonicUserId":profile["auphonicUserId"],"buzzPodId":profile["buzzPodId"],"sourceSha256":j["sourceSha256"],"sourceSize":src.stat().st_size if original_required else a.get("sourceSize"),"rawSeconds":j["duration"],"profileSha256":profile["profileSha256"],"auphonicSeconds":budget.get("auphonicSeconds"),"buzzSeconds":budget.get("buzzSeconds"),"privateAudioToAuphonicAndBuzzsprout":True,"transcriptToLockedChatGPTEditor":True,"extraSpendAllowed":False,"publicationAllowed":False}
    if any(a.get(k)!=v for k,v in checks.items()) or budget.get("profileSha256")!=profile["profileSha256"] or j.get("approvedAuphonicMaxSeconds")!=budget.get("auphonicSeconds"):raise BudgetError("Valt avsnitt saknar matchande ägargodkännande och kostnadsgräns.")
    if not raw.is_file() or sha(raw)!=j.get("flacSha256") or abs(probe(raw)-j["duration"])>.001:raise BudgetError("Lokal eller uppladdad FLAC avviker.")
    if original_required and (sha(src)!=j["sourceSha256"] or abs(probe(src)-j["duration"])>.001):raise BudgetError("Råfilens verifierade innehåll avviker.")
    result={"sourceSha256":j["sourceSha256"],"rawFlacSha256":j["flacSha256"],"rawFlacSize":raw.stat().st_size,"rawSeconds":j["duration"],"profileSha256":profile["profileSha256"],"assets":{k:{"sha256":v["assetSha256"],"size":v["assetSize"],"decodedSeconds":v["assetSeconds"],"driveId":v["driveId"],"driveRevision":v["driveRevision"]} for k,v in profile["assets"].items()},"ownerConsentSha256":canonical_digest(a)}

    if not original_required and j.get("verifiedSourceProof")!=result:raise BudgetError("Tidigare verifierad råfil och lokal FLAC kan inte bindas.")
    return result
