import time,subprocess
from owner_checks import CheckError
_cache={}
def read_allowance(root,pod,source):
    if pod in _cache and time.monotonic()-_cache[pod][0]<30:return _cache[pod][1]
    result=subprocess.run([str(root/'Saldo.exe'),pod],capture_output=True,timeout=490,creationflags=0x08000000)
    if result.returncode or not result.stdout.strip().isdigit():raise CheckError('Buzzsprout kunde inte visa återstående tid för vald podd. Kontrollera inloggningen.')
    seconds=int(result.stdout)
    _cache[pod]=(time.monotonic(),seconds)
    return seconds

