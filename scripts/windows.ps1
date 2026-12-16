$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet build AlaskaLauncher.sln -c Release
if ($LASTEXITCODE) { throw 'Build failed' }
foreach ($test in Get-ChildItem tests -Directory) {
    dotnet run --no-build -c Release --project $test.FullName
    if ($LASTEXITCODE) { throw "Failed $test" }
}
$out = Join-Path ([IO.Path]::GetTempPath()) ("alaska-run-" + [guid]::NewGuid().ToString('N'))
try {
    dotnet publish src/AlaskaLauncher -r win-x64 --self-contained true -c Release -o $out
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $exe = Join-Path $out 'AlaskaLauncher.exe'
    if (!(Test-Path $exe)) { throw 'Missing executable' }
    New-Item -ItemType File -Path (Join-Path $out 'portable.flag') | Out-Null
    $app = Start-Process $exe -PassThru
    try {
        if (!$app.WaitForInputIdle(15000)) { throw 'Window not responding' }
        Start-Sleep -Seconds 3
        $app.Refresh()
        if ($app.HasExited -or !$app.Responding -or $app.MainWindowTitle -ne 'AlaskaLauncher') { throw 'Startup failed' }
        Add-Type -AssemblyName UIAutomationClient
        $window = [Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
        $find = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'Start setup')
        $button = $window.FindFirst([Windows.Automation.TreeScope]::Descendants,$find)
        if (!$button) { throw 'Quick Play not rendered' }
        $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Seconds 1
        $find = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'Continue to Home')
        if (!$window.FindFirst([Windows.Automation.TreeScope]::Descendants,$find)) { throw 'Setup not rendered' }
    } finally {
        if (!$app.HasExited) { $app.CloseMainWindow() | Out-Null }
    }
} finally {
    if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue }
}
