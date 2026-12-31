param(
 [Parameter(Mandatory=$true)][ValidateSet('Upgrade','Rollback','SelfTest')][string]$Mode,
 [ValidatePattern('^[A-Fa-f0-9]{64}$')][string]$ExpectedStartLinkSha256
)
# Astra: original reversible exact-file upgrade, no user data or registry access.
$ErrorActionPreference='Stop'
$oldsha='6E2077FE432362B9CBBADE35B72F4CB2358C765186A164A6F78AE11A3FB41F6B'
$newsha='D02562BC79F6DD6509D0C0AAA2077790FBC2239BB11BF35DE3C5CECEE703B669'
function Assert-Ordinary([string]$Path,[bool]$Leaf){
 if([string]::IsNullOrWhiteSpace($Path)-or $Path -notmatch '^[A-Za-z]:\\' -or [IO.Path]::GetFullPath($Path) -ine $Path){throw 'Canonical local path required'}
 $current=$Path;$first=$true
 while(![string]::IsNullOrWhiteSpace($current)){
  $item=Get-Item -LiteralPath $current -Force -ErrorAction Stop
  if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint)-or $item.FullName -ine $current){throw 'Alternate or reparse path refused'}
  if($first-and $Leaf){if($item.PSIsContainer){throw 'Exact ordinary file required'}}elseif(!$item.PSIsContainer){throw 'Ordinary directory required'}
  $first=$false;$next=Split-Path -Parent $current;if($next-eq $current){break};$current=$next
 }
}
function Hash([string]$Path){(Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash}
function Assert-Hash([string]$Path,[string]$Expected){Assert-Ordinary $Path $true;if((Hash $Path)-ne $Expected){throw 'Exact file SHA256 precondition failed'}}
function Assert-NewSibling([string]$Path,[string]$Directory){
 if([IO.Path]::GetFullPath($Path)-ine $Path-or (Split-Path -Parent $Path)-ine $Directory){throw 'Staging or backup must be a sibling'}
 Assert-Ordinary $Directory $false
 if((Test-Path -LiteralPath $Path)-or $null-ne(Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue)){throw 'Existing staging or backup; no overwrite'}
}
function Assert-Link([string]$Link,[string]$LinkHash,[string]$Target,[string]$Directory){
 Assert-Hash $Link $LinkHash
 $shell=New-Object -ComObject WScript.Shell
 $s=$shell.CreateShortcut($Link)
 if($s.TargetPath-cne $Target-or $s.WorkingDirectory-cne $Directory-or ![string]::IsNullOrEmpty($s.Arguments)){throw 'Start shortcut target, directory or arguments differ'}
}
function Invoke-ExactSwap(
 [string]$Source,[string]$SourceSHA,[string]$Target,[string]$TargetSHA,
 [string]$Link,[string]$LinkSHA,[string]$LinkBackup,[bool]$MakeLinkBackup,
 [string]$Backup
){
 $dir=Split-Path -Parent $Target
 if(@(@($Source,$Target,$Link,$LinkBackup,$Backup)|Group-Object|Where-Object Count -gt 1).Count){throw 'Aliased file roles'}
 Assert-Hash $Source $SourceSHA;Assert-Hash $Target $TargetSHA;Assert-Hash $Link $LinkSHA
 Assert-NewSibling $Backup $dir
 if($MakeLinkBackup){Assert-NewSibling $LinkBackup $dir}else{Assert-Hash $LinkBackup $LinkSHA}
 $staged=Join-Path $dir ('.BloodyClipboard.swap.'+[Guid]::NewGuid().ToString('N')+'.tmp')
 Assert-NewSibling $staged $dir
 # Non-overwriting verified stage and separate exact link copy. Original remains untouched.
 [IO.File]::Copy($Source,$staged,$false);Assert-Hash $staged $SourceSHA
 if($MakeLinkBackup){[IO.File]::Copy($Link,$LinkBackup,$false)}
 Assert-Hash $LinkBackup $LinkSHA
 # Cooperative app is quiescent under its existing session mutex in native mode.
 # Recheck exact bytes and paths immediately before the single atomic file replacement.
 Assert-Hash $Source $SourceSHA;Assert-Hash $Target $TargetSHA;Assert-Hash $Link $LinkSHA
 Assert-Hash $staged $SourceSHA;Assert-NewSibling $Backup $dir
 [IO.File]::Replace($staged,$Target,$Backup,$false)
 # No automatic reverse when an outcome is uncertain. Read back or stop.
 Assert-Hash $Target $SourceSHA;Assert-Hash $Backup $TargetSHA
 Assert-Hash $Link $LinkSHA;Assert-Hash $LinkBackup $LinkSHA
 if(Test-Path -LiteralPath $staged){throw 'Unexpected remaining staging file; inspect without retry'}
 [pscustomobject]@{status='verified';installedSha256=$SourceSHA;backupSha256=$TargetSHA;startLinkSha256=$LinkSHA}
}
if($Mode-eq 'SelfTest'){
 $root=Join-Path $PSScriptRoot ('fictional-swap-'+[Guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $root|Out-Null
 function Fixture([string]$name,[string]$data){$p=Join-Path $root $name;[IO.File]::WriteAllText($p,$data);return $p}
 function Expect-Refusal([scriptblock]$Action,[string]$name){$refused=$false;try{& $Action|Out-Null}catch{$refused=$true};if(!$refused){throw "Expected refusal: $name"};Write-Output "PASS refusal: $name"}
 $src=Fixture 'candidate.fake' 'fictional new bytes';$target=Fixture 'installed.fake' 'fictional old bytes';$link=Fixture 'shortcut.fake' 'fictional start link'
 $a=Hash $src;$b=Hash $target;$l=Hash $link;$backup=Join-Path $root 'old.fake';$linkcopy=Join-Path $root 'linkcopy.fake';$newbackup=Join-Path $root 'new.fake'
 Expect-Refusal {Invoke-ExactSwap $src ('0'*64) $target $b $link $l $linkcopy $true $backup} 'wrong source hash'
 Expect-Refusal {Invoke-ExactSwap $src $a $target ('0'*64) $link $l $linkcopy $true $backup} 'wrong target hash'
 Expect-Refusal {Invoke-ExactSwap $src $a $target $b $link ('0'*64) $linkcopy $true $backup} 'wrong link hash'
 [IO.File]::WriteAllText($backup,'existing unrelated fixture')
 Expect-Refusal {Invoke-ExactSwap $src $a $target $b $link $l $linkcopy $true $backup} 'existing backup no overwrite'
 if([IO.File]::ReadAllText($backup)-cne 'existing unrelated fixture'){throw 'Existing backup mutated'}
 $backup=Join-Path $root 'old-verified.fake'
 Expect-Refusal {Invoke-ExactSwap $src $a $target $b $link $l $linkcopy $false $backup} 'missing link backup during rollback'
 if((Hash $target)-ne $b-or(Hash $link)-ne $l-or @(Get-ChildItem -LiteralPath $root -Filter '*.tmp').Count-ne 0){throw 'Refusal side effect'}
 Write-Output 'PASS refusal paths preserve target, link and staging'
 $result=Invoke-ExactSwap $src $a $target $b $link $l $linkcopy $true $backup
 if($result.status-ne 'verified'-or(Hash $target)-ne $a-or(Hash $backup)-ne $b-or(Hash $link)-ne $l-or(Hash $linkcopy)-ne $l){throw 'Upgrade oracle'}
 Write-Output 'PASS exact same-volume atomic synthetic upgrade and link snapshot'
 Expect-Refusal {Invoke-ExactSwap $src $a $target $b $link $l $linkcopy $true $backup} 'duplicate upgrade rejected'
 $result=Invoke-ExactSwap $backup $b $target $a $link $l $linkcopy $false $newbackup
 if($result.status-ne 'verified'-or(Hash $target)-ne $b-or(Hash $backup)-ne $b-or(Hash $newbackup)-ne $a-or(Hash $link)-ne $l-or(Hash $linkcopy)-ne $l){throw 'Rollback oracle'}
 Write-Output 'PASS exact atomic synthetic rollback; both backups and untouched original link preserved'
 Expect-Refusal {Invoke-ExactSwap $backup $b $target $a $link $l $linkcopy $false $newbackup} 'duplicate rollback rejected'
 if((Hash $target)-ne $b-or(Hash $newbackup)-ne $a-or(Hash $link)-ne $l){throw 'Duplicate rollback side effect'}
 $mutexName='Local\BloodyClipboard.FictionalSwap.'+[Guid]::NewGuid().ToString('N')
 $one=$false;$two=$false;$m1=[Threading.Mutex]::new($true,$mutexName,[ref]$one)
 try{$m2=[Threading.Mutex]::new($true,$mutexName,[ref]$two);try{if(!$one-or $two){throw 'Cooperative mutex exclusion failed'}}finally{if($two){$m2.ReleaseMutex()};$m2.Dispose()}}finally{if($one){$m1.ReleaseMutex()};$m1.Dispose()}
 Write-Output 'PASS fictional unique mutex owner and second-instance refusal'
 Write-Output 'PASS 11 isolated fixture controls; no installed files, Start shortcut, user history, registry or process touched'
 return
}
if([string]::IsNullOrWhiteSpace($ExpectedStartLinkSha256)){throw 'Exact previously reviewed Start link SHA256 is required'}
$base=[Environment]::GetFolderPath('LocalApplicationData');$programs=[Environment]::GetFolderPath('Programs')
if([string]::IsNullOrWhiteSpace($base)-or [string]::IsNullOrWhiteSpace($programs)){throw 'Known folders unavailable'}
$dir=Join-Path $base 'Programs\Bloody Clipboard';$target=Join-Path $dir 'BloodyClipboard.exe';$link=Join-Path $programs 'Bloody Clipboard.lnk'
$source=Join-Path $PSScriptRoot 'BloodyClipboard.exe';$backup=Join-Path $dir 'BloodyClipboard.rollback-0.1.1.4.exe';$newbackup=Join-Path $dir 'BloodyClipboard.rollback-0.1.2.0.exe';$linkcopy=Join-Path $dir 'Bloody Clipboard.0.1.1.4.start-menu.lnk'
Assert-Ordinary $dir $false;Assert-Ordinary $programs $false
Assert-Link $link $ExpectedStartLinkSha256 $target $dir
if(Get-Process -Name BloodyClipboard -ErrorAction SilentlyContinue){throw 'Exit Bloody Clipboard normally first; session-only history ends on exit'}
$created=$false;$mutex=[Threading.Mutex]::new($true,'Local\BloodyClipboard.UserSession',[ref]$created)
try{
 if(!$created){throw 'Existing application session mutex; normal Exit required'}
 if(Get-Process -Name BloodyClipboard -ErrorAction SilentlyContinue){throw 'Bloody Clipboard appeared; hold without change'}
 Assert-Link $link $ExpectedStartLinkSha256 $target $dir
 try{
  if($Mode-eq 'Upgrade'){$result=Invoke-ExactSwap $source $newsha $target $oldsha $link $ExpectedStartLinkSha256 $linkcopy $true $backup}
  else{$result=Invoke-ExactSwap $backup $oldsha $target $newsha $link $ExpectedStartLinkSha256 $linkcopy $false $newbackup}
  Assert-Link $link $ExpectedStartLinkSha256 $target $dir
  $result|Add-Member -NotePropertyName mode -NotePropertyValue $Mode
  $result|Add-Member -NotePropertyName utc -NotePropertyValue ([DateTime]::UtcNow.ToString('o'))
  $result|ConvertTo-Json -Compress
  Write-Output 'Exact replacement verified. Original Start link unchanged. No application launch, capture, startup or registry change.'
 }catch{Write-Output 'Replacement held or uncertain; preserve any staged file and backups. Inspect exact target and link hashes. No automatic retry or reversal.';throw}
}finally{if($created){$mutex.ReleaseMutex()};$mutex.Dispose()}