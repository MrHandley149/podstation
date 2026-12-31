$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
$exe=Join-Path $PSScriptRoot 'build\PodStation-1.1-Setup.exe'
$asm=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
$zip=[IO.Compression.ZipArchive]::new($asm.GetManifestResourceStream('payload'))
$files='Poddstation.exe Saldo.exe Usage.exe Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll WebView2-LICENSE.txt WebView2-NOTICE.txt main.xaml settings.xaml locale.txt allowance.py catalogue.py cost_gate.py engine.py jingle.py owner_checks.py profiles.py runtime_paths.py studio.py redaktor.ps1 requirements.txt downloads.txt'.Split(' ')
if(Compare-Object $files $zip.Entries.FullName){throw 'Unexpected file set'}
foreach($entry in $zip.Entries){
 $name=$entry.FullName
 $inputStream=$entry.Open()
 $mem=[IO.MemoryStream]::new()
 $inputStream.CopyTo($mem)
 $inputStream.Dispose()
 $data=$mem.ToArray()
 if($name -notmatch '\.(dll|exe)$'){
  $base=if($name -match '^(WebView2-|requirements|downloads)'){$PSScriptRoot}else{"$PSScriptRoot\src"}
  $hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($data)).Replace('-','')
  if((Get-FileHash (Join-Path $base $name)).Hash -ne $hash){throw "Mismatch: $name"}
 }
 if($name -notmatch '\.dll$'){
  foreach($enc in [Text.Encoding]::ASCII,[Text.Encoding]::Unicode){
   if($enc.GetString($data) -match '(?i)[a-z]:\\users\\|@gmail\.com|BEGIN (RSA |EC )?PRIVATE KEY|gh[pousr]_[a-z0-9]{32,}'){throw "Check privacy: $name"}
  }
 }
}
"Verified $($files.Count) payload entries"
$zip.Dispose()
