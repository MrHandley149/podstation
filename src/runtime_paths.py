from pathlib import Path
import os,shutil
import sys
def system_shell():
    return str(Path(os.environ["SystemRoot"])/"System32/WindowsPowerShell/v1.0/powershell.exe")
def editor_shell():
    # The desktop app does not inherit the development shell's PATH.
    from owner_checks import CheckError
    path=Path(__file__).resolve().parent/"shell/pwsh.exe"
    if path.is_file():return str(path)
    raise CheckError("PowerShell 7 för redaktören saknas. Ingen bearbetning startas.")
