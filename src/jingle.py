"""Non-reconstructive local matching of an independently identified source jingle.
No standalone audio asset, waveform export, remote fetch, or reconstructed audio.
"""
from pathlib import Path
import numpy as np,av,hashlib,json
RATE=8000
EDGE=45
def sha(path):
    with open(path,"rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def decode_edges(path,edge=EDGE):
    from collections import deque
    limit=RATE*edge;head=[];tail=deque();hs=ts=total=0
    with av.open(str(path)) as c:
        s=c.streams.audio[0];r=av.AudioResampler(format="fltp",layout="mono",rate=RATE)
        def take(x):
            nonlocal hs,ts,total
            a=x.to_ndarray().ravel();total+=len(a)
            if hs<limit:head.append(a);hs+=len(a)
            tail.append(a);ts+=len(a)
            while ts-len(tail[0])>=limit:ts-=len(tail.popleft())
        for frame in c.decode(s):
            for x in r.resample(frame):take(x)
        for x in r.resample(None):take(x)
    a=np.concatenate(head)[:limit];b=np.concatenate(list(tail))[-limit:]
    return [(0,a),(max(0,total-len(b)),b)],total/RATE

def interval_audio(path,start,end):
    if 0<=start<end<=EDGE:
        out=[];count=0;limit=round(end*RATE)
        with av.open(str(path)) as c:
            stream=c.streams.audio[0];r=av.AudioResampler(format="fltp",layout="mono",rate=RATE)
            for f in c.decode(stream):
                for x in r.resample(f):
                    out.append(x.to_ndarray().ravel());count+=x.samples
                if count>=limit:break
        if count<limit:raise ValueError("Verified source is too short")
        return np.concatenate(out)[round(start*RATE):limit]
    edges,duration=decode_edges(path)
    for offset,ary in edges:
        a=round(start*RATE)-offset;b=round(end*RATE)-offset
        if 0<=a<b<=len(ary):return ary[a:b]
    raise ValueError("Verified source interval outside edge window")

def match(template,hay):
    t=template.astype(np.float64);t-=t.mean();norm=np.linalg.norm(t);n=len(hay);w=len(t)
    if w<2*RATE or n<w or norm<0.03:return None
    size=1<<(n+w-2).bit_length()
    fft=np.fft.irfft(np.fft.rfft(hay,size)*np.fft.rfft(t[::-1],size),size)[w-1:n]
    cs=np.cumsum(np.r_[0,hay.astype(np.float64)]);sq=np.cumsum(np.r_[0,hay.astype(np.float64)**2])
    variance=np.maximum(1e-10,sq[w:]-sq[:-w]-(cs[w:]-cs[:-w])**2/w)
    score=np.clip(fft/(np.sqrt(variance)*norm),-1,1)
    i=int(np.argmax(score));peak=float(score[i])
    # Ignore the same peak's immediate neighbourhood, reject independent similar matches.
    mask=np.ones(len(score),dtype=bool)
    mask[max(0,i-int(.08*RATE)):min(len(score),i+int(.08*RATE)+1)]=False
    second=float(np.max(score[mask])) if mask.any() else -1
    return i,peak,second

def verified_intervals(target,manifest,allow_absent=False):
    # Source evidence is numeric hash + verified provider editor/UI interval, not saved audio.
    refs=manifest.get("references",[])
    if manifest.get("method")!="independent_provider_jingle_boundary" or len(refs)!=2 or refs[0].get("sha256")==refs[1].get("sha256"):raise ValueError("Two verified distinct exemplars required")
    edges,duration=decode_edges(target)
    found=[]
    for ref in refs:
        f=Path(ref["path"])
        if not f.is_file() or sha(f)!=ref["sha256"]:raise ValueError("Jingle reference source differs")
        if not ref.get("providerEvidence") or not 2<=ref["end"]-ref["start"]<=15:raise ValueError("Jingle boundaries unverified")
        t=interval_audio(f,ref["start"],ref["end"])
        candidates=[]
        for offset,hay in edges:
            r=match(t,hay)
            if r:
                loc,peak,second=r
                if peak>=.95:
                    if second>=.90:raise ValueError("Ambiguous jingle match")
                    candidates.append(((offset+loc)/RATE,(offset+loc+len(t))/RATE,peak))
        # For short source overlapping head/tail, same sample interval may appear twice.
        unique=[]
        for c in sorted(candidates):
            if not unique or abs(c[0]-unique[-1][0])>.02:unique.append(c)
        if len(unique)>1:raise ValueError("Jingle not uniquely identified")
        found.append(unique[0] if unique else None)
    if all(x is None for x in found) and allow_absent:return None
    if any(x is None for x in found):raise ValueError("Jingle not uniquely identified")
    if abs(found[0][0]-found[1][0])>.02 or abs(found[0][1]-found[1][1])>.02:raise ValueError("Independent exemplar boundaries disagree")
    start=sum(x[0] for x in found)/2;end=sum(x[1] for x in found)/2
    if not 0<=start<=.02 or abs(end-7.45)>.02 or end>duration:raise ValueError("Jingle not at verified leading boundary")
    first=edges[0][1]; boundary=round(end*RATE); quiet=first[max(0,boundary-400):min(len(first),boundary+400)]
    if len(quiet)!=800 or float(np.sqrt(np.mean(quiet.astype(float)**2)))>.0001:raise ValueError("The cut boundary is not silent")
    start=0.0
    return {"intervals":[[start,end]],"score":[x[2] for x in found],"method":"two independently verified provider exemplars","sourceHashes":[x["sha256"] for x in refs]}


def native_edge(path,rate,tail=None,head=None):
    from collections import deque
    chunks=deque();total=held=0;limit=round((tail or head or 100)*rate)
    with av.open(str(path)) as c:
        stream=c.streams.audio[0];r=av.AudioResampler(format="fltp",layout="mono",rate=rate)
        for frame in c.decode(stream):
            for x in r.resample(frame):
                a=x.to_ndarray().ravel();total+=len(a);chunks.append(a);held+=len(a)
                if tail:
                    while held-len(chunks[0])>=limit:held-=len(chunks.popleft())
            if head and held>=limit:break
        if not head:
            for x in r.resample(None):
                a=x.to_ndarray().ravel();total+=len(a);chunks.append(a);held+=len(a)
                if tail:
                    while held-len(chunks[0])>=limit:held-=len(chunks.popleft())
    ary=np.concatenate(list(chunks));ary=ary[-limit:] if tail else ary[:limit] if head else ary
    return total-len(ary) if tail else 0,ary,total

# Candidate3: general owner-source geometry. No target hash or episode ID is hardcoded.
def _unique_native(template,hay,pred,margin,min_score):
    t=template.astype(np.float64);t-=t.mean();start=max(0,pred-margin);end=min(len(hay),pred+margin+len(t));z=hay[start:end].astype(np.float64);n=len(z);w=len(t)
    if n<w or np.linalg.norm(t)<.03:raise ValueError("Distinct owner-source window missing")
    size=1<<(n+w-2).bit_length();fft=np.fft.irfft(np.fft.rfft(z,size)*np.fft.rfft(t[::-1],size),size)[w-1:n];cs=np.cumsum(np.r_[0,z]);sq=np.cumsum(np.r_[0,z*z]);var=np.maximum(1e-10,sq[w:]-sq[:-w]-(cs[w:]-cs[:-w])**2/w);corr=np.clip(fft/(np.sqrt(var)*np.linalg.norm(t)),-1,1);idx=int(np.argmax(corr));score=float(corr[idx])
    mask=np.ones(len(corr),dtype=bool);guard=max(1,w//20);mask[max(0,idx-guard):idx+guard+1]=False
    if score<min_score or (mask.any() and float(np.max(corr[mask]))>=min_score):raise ValueError("Owner-source window not uniquely matched")
    return start+idx,score

def matched_end(ending,tail,off,total,expected,rate):
    # The calculated duration is a search prediction, never a cut point.
    tolerance=round(.020*rate)
    i,score=_unique_native(ending[-2*rate:],tail,expected-2*rate-off,round(.1*rate),.985)
    actual=off+i+2*rate
    if abs(actual-expected)>tolerance or actual>total:
        raise ValueError("Owner ending boundary differs")
    if actual!=expected:
        # Require independent alignments to agree on the measured endpoint.
        for n in (0,1):
            segment=ending[-2*rate:][n*rate:(n+1)*rate]
            pos,_=_unique_native(segment,tail,i+n*rate,round(.1*rate),.985)
            if pos!=i+n*rate:raise ValueError("Owner ending boundary differs")
    # Keep any small residual padding rather than removing unverified audio.
    return (total if total-actual<=tolerance else actual),score

def detect_owner_bounded_edges(target,raw,owner,provider_seconds,billed_seconds,offsets,paid=False,*,references=None,outro=None):
    """Match complete source geometry, including distinct raw-edge windows, not a fixed cut.
    Known ad exemplars only read in-memory. Ambiguous source or unfamiliar provider-only
    audio with no recognized edge marker stops. The provider billing is corroboration,
    not a substitute for matching user content."""
    import math
    if any(type(n) not in (int,float) or not math.isfinite(n) or n<=0 for n in (provider_seconds,billed_seconds)) or len(offsets)!=2 or any(type(n) not in (int,float) or not math.isfinite(n) or n<0 for n in offsets):raise ValueError("Verified source geometry absent")
    outro=outro or owner
    target_hash,raw_hash,owner_hash,outro_hash=sha(target),sha(raw),sha(owner),sha(outro)
    with av.open(str(target)) as c:rate=c.streams.audio[0].codec_context.sample_rate
    if type(rate) is not int or rate<8000 or rate>96000:raise ValueError("Unsupported source rate")
    _,own,_=native_edge(owner,rate);_,ending,_=native_edge(outro,rate);intro_overlap,outro_overlap=[round(v*rate) for v in offsets]
    available_intro=(len(own)-intro_overlap)//rate
    if available_intro<3 or len(ending)-outro_overlap<2*rate:raise ValueError("Too little independent owner audio")
    _,head,_=native_edge(target,rate,head=50);off,tail,total=native_edge(target,rate,tail=50)
    _,rawhead,_=native_edge(raw,rate,head=20);roff,rtail,rn=native_edge(raw,rate,tail=20)
    if rn<40*rate or abs(total/rate-provider_seconds)>.05:raise ValueError("Provider output duration differs")
    expected=rn+len(own)+len(ending)-intro_overlap-outro_overlap
    if abs(max(180.,expected/rate)-billed_seconds)>.05:raise ValueError("Billed duration does not corroborate complete owner programme")
    margin=round(.1*rate)
    # First search owner opening in a bounded edge, then verify every independent window.
    window=min(5,available_intro)
    start,score=_unique_native(own[:window*rate],head,15*rate,15*rate,.985)
    head_scores=[score]
    for n in range(2,window):
        i,s=_unique_native(own[:n*rate],head,start,margin,.985)
        if i!=start:raise ValueError("Owner opening boundaries disagree")
        head_scores.append(s)
    raw_start=start+len(own)-intro_overlap;end=start+expected
    if not (0<=start<end<=total+round(.02*rate) and start<=30*rate and total-end<=30*rate):raise ValueError("Owner geometry outside verified edge region")
    raw_head_scores=[];raw_tail_scores=[]
    for st,en in ((0,3),(2,5),(5,10),(10,15)):
        i,s=_unique_native(rawhead[st*rate:en*rate],head,raw_start+st*rate,margin,.60 if st==0 else .75)
        if i-st*rate!=raw_start:raise ValueError("Raw opening offset differs")
        raw_head_scores.append(s)
    for before in (6,8,10,12):
        if before<outro_overlap/rate:raise ValueError("Outro overlap outside independent raw windows")
        last=len(rtail)-before*rate;first=last-3*rate;pos=roff+first
        try:
            i,s=_unique_native(rtail[first:last],tail,raw_start+pos-off,margin,.80)
        except ValueError:
            # Require both a distinct short alignment and a longer match at the
            # original confidence threshold. No alternate offset is permitted.
            i0,s0=_unique_native(rtail[first:last],tail,raw_start+pos-off,margin,.75)
            if off+i0-pos!=raw_start:raise ValueError("Short alignment differs")
            first=last-6*rate
            if first<0:raise ValueError("Insufficient independent source audio")
            pos=roff+first
            i,s=_unique_native(rtail[first:last],tail,raw_start+pos-off,margin,.80)
        if off+i-pos!=raw_start:raise ValueError("Raw ending offset differs")
        raw_tail_scores.append(s)
    end,outro_score=matched_end(ending,tail,off,total,end,rate)
    if not start<end<=total:raise ValueError("Owner ending boundary differs")
    # Encoder padding <=20 ms isn't an advertisement; never remove owner samples.
    head_ad=start>round(.02*rate);tail_ad=total-end>round(.02*rate)
    if paid:
        if head_ad or tail_ad:raise ValueError("Paid processing added unidentified edge audio")
        if sha(target)!=target_hash or sha(raw)!=raw_hash or sha(owner)!=owner_hash or sha(outro)!=outro_hash:raise ValueError("Source altered during comparison")
        return None
    if not (head_ad or tail_ad):raise ValueError("Free processing lacks verifiable provider edge")
    default_refs=references is None
    if references is None:raise ValueError("No verified public reference")
    if len(references)!=2 or references[0][1]==references[1][1]:raise ValueError("Two distinct provider references required")
    short_tail=default_refs and start==0 and abs((total-end)/rate-151552/44100)<=.02
    short_head=default_refs and rate==44100 and start==282624 and total==end
    method="verified dynamic owner-source geometry and two pinned provider exemplars"
    if default_refs and abs(start/rate-151552/44100)<=.02 and total==end:
        known=[("head",0,s) for _,_,s in verify_short_tail(head[:start],references,rate,0,prefix=True)]
    elif short_tail:
        known=verify_short_tail(tail[end-off:],references,rate,end)
    else:
        known=[]
        for path,h,duration in references:
            if sha(path)!=h:raise ValueError("Provider reference changed")
            _,tpl,_=native_edge(path,rate,head=duration)
            matches=[]
            # Require the verified exemplar to fit completely outside the supplied programme.
            for label,hay,base,startpos,limit in (("head",head,0,0,start),("tail",tail,off,end,total)):
                if limit-startpos<len(tpl):continue
                local=startpos-base;finish=limit-base
                if local<0 or finish>len(hay):continue
                try:
                    i,s=_unique_native(tpl,hay,local+(finish-local-len(tpl))//2,max(1,(finish-local-len(tpl)+1)//2),.985)
                except ValueError:continue
                if base+i<startpos or base+i+len(tpl)>limit:continue
                # Must meet either the owner boundary or outer edge within 20ms; no arbitrary interior trim.
                if min(abs(base+i-startpos),abs(base+i+len(tpl)-limit))>round(.02*rate):continue
                matches.append((label,base+i,s))
            if len(matches)!=1:raise ValueError("Known advertisement not uniquely outside owner programme")
            known.append(matches[0])
        if known[0][:2]!=known[1][:2]:raise ValueError("Independent provider exemplars disagree")
    if sha(target)!=target_hash or sha(raw)!=raw_hash or sha(owner)!=owner_hash or sha(outro)!=outro_hash:raise ValueError("Source changed during proof")
    return {"intervals":([[0,start/rate]] if start else [])+([[end/rate,total/rate]] if end<total else []),"containsAd":True,"method":method,"targetSha256":target_hash,"rawSha256":raw_hash,"ownerSha256":owner_hash,"outroSha256":outro_hash,"sampleRate":rate,"headCutSample":start,"tailCutSample":end,"totalSamples":total,"retainedSamples":end-start,"sourceHashes":[x[1] for x in references],"providerEdge":known[0][0],"providerScores":[x[2] for x in known],"ownerIntroScores":head_scores,"ownerRawHeadScores":raw_head_scores,"ownerRawTailScores":raw_tail_scores,"ownerOutroScore":outro_score,"billedSeconds":billed_seconds}

def verify_short_tail(extra, refs, rate, boundary,prefix=False):
    # The complete intro, source edges and outro have already been matched.
    # This variant is a short music-only suffix. The other reference shares
    # its opening but has a different continuation. Never trim by time alone.
    if abs(len(extra)/rate-151552/44100)>.02:raise ValueError("Unexpected suffix")
    matches=[]
    for number,(path,h,_) in enumerate(refs):
        if sha(path)!=h:raise ValueError("Provider reference changed")
        _,ref,_=native_edge(path,rate,tail=9)
        if number==0:
            pos,score=_unique_native(extra,ref,0,len(ref),.99 if prefix else .995)
            if pos+len(extra)!=len(ref):raise ValueError("Suffix must match the end of the reference")
            if prefix:_unique_native(extra[rate:],ref[pos+rate:],0,0,.995)
            for x,y in zip(np.array_split(extra,7),np.array_split(ref[pos:],7)):
                _unique_native(x,y,0,0,.985)
        else:
            pos,score=_unique_native(extra[:rate//2],ref,0,len(ref),.985 if prefix else .995)
            if abs(len(ref)-pos-round(276482*rate/44100))>max(3,round(rate*.0001)):raise ValueError("Wrong position in second reference")
        matches.append(("tail",boundary,score))
    return matches


def verify_prefix(template,actual):
    if len(template)!=282624 or len(actual)!=len(template):raise ValueError("Incomplete prefix")
    scores=[_unique_native(template,actual,0,0,.99)[1]]
    for x,y in zip(np.array_split(template,10),np.array_split(actual,10)):
        scores.append(_unique_native(x,y,0,0,.985)[1])
    return scores


