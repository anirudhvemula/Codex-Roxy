param(
    [Parameter(Mandatory=$true)][string]$Report,
    [ValidateRange(10,600)][int]$Seconds=150
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$tree=[Windows.Automation.TreeScope]::Descendants
$desktop=[Windows.Automation.AutomationElement]::RootElement
$button=[Windows.Automation.PropertyCondition]::new(
    [Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Button)
function Write-Reading([string]$line) {
    "$(Get-Date -Format 'HH:mm:ss.fff')  $line" | Add-Content -LiteralPath $Report -Encoding UTF8
}
function Test-ChatButton($root,[string]$name) {
    $label=[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name)
    $item=$root.FindFirst($tree,[Windows.Automation.AndCondition]::new($button,$label))
    return ($null -ne $item -and !$item.Current.IsOffscreen)
}
function Get-ChatState {
    $state='Unknown'
    foreach($app in (Get-Process -Name ChatGPT,Codex -ErrorAction SilentlyContinue)){
        if($app.MainWindowHandle -eq 0){continue}
        $root=[Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
        if(!$root){continue}
        foreach($name in 'Stop','Stop generating','Queue','Running command','Thinking'){
            if(Test-ChatButton $root $name){return 'Working'}
        }
        foreach($name in 'Dictate','Send','Start voice mode','Send message'){
            if(Test-ChatButton $root $name){$state='Ready';break}
        }
    }
    return $state
}
function Get-PetState([int]$processId) {
    $owner=[Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ProcessIdProperty,$processId)
    foreach($window in $desktop.FindAll([Windows.Automation.TreeScope]::Children,$owner)){
        if($window.Current.Name -notlike 'Roxy*' -or $window.Current.IsOffscreen){continue}
        foreach($node in $window.FindAll($tree,[Windows.Automation.Condition]::TrueCondition)){
            if($node.Current.Name -match '^Roxy . (ChatGPT is working|Waiting for a prompt|Standing by|Napping until reset|Racing you)$'){
                return $Matches[1]
            }
        }
    }
    return 'Not visible'
}

if(Test-Path -LiteralPath $Report){throw 'Choose a new report path to preserve existing readings.'}
Write-Reading "Live check | One process must match working and four consecutive idle samples | $Seconds seconds"
$timer=[Diagnostics.Stopwatch]::StartNew()
$pet=$null
$last=''
$worked=$false
$stable=0
$started=0
while($timer.Elapsed.TotalSeconds -lt $Seconds){
    try{
        if($pet -and $pet.HasExited){
            Write-Reading "PID $($pet.Id) exited with code $($pet.ExitCode). Resetting the test."
            $pet.Dispose();$pet=$null
            $worked=$false;$stable=0;$last=''
        }
        if(!$pet){
            $candidate=Get-Process -Name Roxy -ErrorAction SilentlyContinue | Select-Object -First 1
            if($candidate){
                # Keep a handle open so a later exit can be distinguished from a UI lookup failure.
                $null=$candidate.Handle
                $pet=$candidate;$started++
                Write-Reading "Attached to PID $($pet.Id), version $($pet.MainModule.FileVersionInfo.FileVersion)"
            }
        }
        if(!$pet){$row='Waiting for Roxy to start'}
        else{
            $app=Get-ChatState
            $dog=Get-PetState $pet.Id
            $row="PID $($pet.Id) | ChatGPT = $app | Roxy = $dog"
            if($app -eq 'Working' -and $dog -eq 'ChatGPT is working'){$worked=$true}
            if($worked -and $app -eq 'Ready' -and $dog -eq 'Waiting for a prompt'){$stable++}
            else{$stable=0}
        }
        if($last -ne $row -or $stable -gt 0){
            if($stable -gt 0){Write-Reading "$row | Idle $stable/4"}else{Write-Reading $row}
            $last=$row
        }
        if($stable -ge 4 -and !$pet.HasExited){
            Write-Reading "PASS - PID $($pet.Id) stayed running from work through four idle samples."
            $pet.Dispose()
            exit 0
        }
    } catch {
        $stable=0
        $code=$_.Exception.GetType().Name
        if($last -ne $code){Write-Reading "Sampling interrupted ($code), retrying.";$last=$code}
    }
    Start-Sleep -Milliseconds 950
}
if($pet){$pet.Dispose()}
Write-Reading "INCONCLUSIVE - Saw $started process(es). No complete working-to-idle cycle on the same PID."
exit 2
