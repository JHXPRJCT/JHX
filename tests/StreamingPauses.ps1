param([Parameter(Mandatory)][string]$Log)
$ErrorActionPreference='Stop'
$start=$null
$sample=$null
$used=$null
$budget=$null
$loans=$null
$room=$null
$delay=$null
$fps=$null
$tail=$null
$peak=$null
$invariant=[Globalization.CultureInfo]::InvariantCulture
foreach($line in [IO.File]::ReadLines((Resolve-Path -LiteralPath $Log).Path)) {
 if($line -match 'own in use (\d+) MB of a budget of (\d+) MB'){
   $used=[int]$Matches[1];$budget=[int]$Matches[2];$sample=[DateTimeOffset]::Parse($line.Split(' ')[0],$invariant)
 }elseif($line -match 'times between presents over (\d+) frames: .*?95th percentile ([0-9.]+), 99th ([0-9.]+), longest ([0-9.]+)'){
   $tail=$Matches[2];$peak=$Matches[3]
 }elseif($line -match 'larp_gpu::host: ([0-9.]+) fps,'){
   $fps=$Matches[1]
 }elseif($line -match 'the title holds the game for the streaming .*budget stands at (\d+) MB .*under the (\d+) MB .*card_room_mb=(\d+)'){
   $start=[DateTimeOffset]::Parse($line.Split(' ')[0],$invariant)
   $loans=$Matches[1];$delay=$Matches[2];$room=$Matches[3]
   $snapshot=@($sample,$used,$budget,$fps,$tail,$peak)
 }elseif($null -ne $start -and $line -match 'streaming pause is over with the budget at (\d+) MB'){
   $end=[DateTimeOffset]::Parse($line.Split(' ')[0],$invariant)
   [pscustomobject]@{
      Istanbul=$start.ToOffset([timespan]::FromHours(3)).ToString('HH:mm:ss.fff')
      Pause_ms=[math]::Round(($end-$start).TotalMilliseconds)
      Requested_MB=$delay;Start_MB=$loans;End_MB=$Matches[1];Room_MB=$room
      PrevSampleAge_ms=if($snapshot[0]){[math]::Round(($start-$snapshot[0]).TotalMilliseconds)}
      PrevUsed_MB=$snapshot[1];PrevBudget_MB=$snapshot[2];PrevFPS=$snapshot[3];PrevP95_ms=$snapshot[4];PrevP99_ms=$snapshot[5]
   }
   $start=$null
 }
}
if($null -ne $start){Write-Warning 'Log ended before a matching pause end.'}
