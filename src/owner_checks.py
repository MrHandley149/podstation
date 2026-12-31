from pathlib import Path
import os
from runtime_paths import system_shell
class CheckError(ValueError): pass
def require_private_directory(path):
    """Read-only Windows ACL gate. Installer must provision it explicitly."""
    import subprocess
    p=Path(path)
    if not p.is_dir():raise CheckError("Den privata arbetsmappen är inte installerad.")
    env=os.environ.copy();env["PODDSTATION_VERIFY_PRIVATE_DIR"]=str(p)
    script=r"""$env:PSModulePath=$PSHOME+'\Modules'; $ErrorActionPreference='Stop'; $p=$env:PODDSTATION_VERIFY_PRIVATE_DIR; $item=Get-Item -LiteralPath $p; $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User; $acl=Get-Acl -LiteralPath $p; $rules=@($acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])); if(!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or !$acl.AreAccessRulesProtected -or $acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -cne $sid.Value -or $rules.Count -ne 1 -or $rules[0].IdentityReference.Value -cne $sid.Value -or $rules[0].AccessControlType -ne [Security.AccessControl.AccessControlType]::Allow -or ($rules[0].FileSystemRights -band [Security.AccessControl.FileSystemRights]::FullControl) -ne [Security.AccessControl.FileSystemRights]::FullControl){exit 9}"""
    try:r=subprocess.run([system_shell(),"-NoLogo","-NoProfile","-Command",script],env=env,capture_output=True,timeout=30,creationflags=0x08000000)
    except OSError:raise CheckError("Windows kunde inte starta behörighetskontrollen för arbetsmappen.")
    except subprocess.TimeoutExpired:raise CheckError("Windows svarade inte på behörighetskontrollen inom 30 sekunder.")
    if r.returncode:raise CheckError("Den privata arbetsmappen saknar exklusiv ägarbehörighet.")


