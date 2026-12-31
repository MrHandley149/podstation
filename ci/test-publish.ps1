$ErrorActionPreference='Stop'
$env:GITHUB_REF_NAME='v1.2.3'
$env:GITHUB_SHA='simulated'
$env:GITHUB_EVENT_NAME='push'
$env:GITHUB_REF='refs/tags/v1.2.3'
$env:GITHUB_REPOSITORY='MrHandley149/podstation'
function gh {
 $global:LASTEXITCODE=0
 if($args[0] -eq 'release'){if($args[1] -ne 'upload'){throw 'unexpected command'};return}
 $endpoint=$args[1]
 if($endpoint -like '*/commits/*'){return (@{sha='simulated'}|ConvertTo-Json)}
 if($endpoint -like '*/latest'){return (@{tag_name=$global:latest}|ConvertTo-Json)}
 if($args -contains 'POST'){return '{"draft":true,"id":1,"tag_name":"v1.2.3"}'}
 if($args -contains 'PATCH'){$global:published=$true;return '{"draft":false,"tag_name":"v1.2.3","html_url":"mock"}'}
 if($endpoint -like '*/releases/1'){
  $assets=@(Get-ChildItem -File|ForEach-Object {@{name=$_.Name;state='uploaded';digest=('sha256:'+(Get-FileHash $_.FullName).Hash)}})
  if($global:bad){$assets[0].digest='wrong'}
  return (@{assets=$assets;tag_name='v1.2.3';draft=$true;prerelease=$false}|ConvertTo-Json -Depth 4)
 }
 throw 'unexpected endpoint'
}
foreach($scenario in 'good','corrupt','old','manual'){
 $global:latest=if($scenario -eq 'old'){'v1.3'}else{'v1.1'}
 $global:bad=$scenario -eq 'corrupt'
 $env:GITHUB_EVENT_NAME=if($scenario -eq 'manual'){'workflow_dispatch'}else{'push'}
 $global:published=$false
 try{& ./ci/publish.ps1}catch{if($scenario -eq 'good'){throw};$_.Exception.Message}
 if($global:published -ne ($scenario -eq 'good')){throw "wrong result: $scenario"}
 "$scenario OK"
}