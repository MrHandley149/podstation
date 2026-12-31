from math import isfinite
from hashlib import sha256
class BudgetError(ValueError): pass
def identity(x):
    if not isinstance(x,dict) or not isinstance(x.get('input_file'),str) or not isinstance(x.get('service'),str) or x.get('type') not in ('intro','outro') or type(x.get('offset')) not in (int,float) or not isfinite(x['offset']):
        raise BudgetError('Intro/outro-referensen kunde inte verifieras.')
    return (x['type'],float(x['offset']),sha256(x['input_file'].encode()).hexdigest(),sha256(x['service'].encode()).hexdigest())
