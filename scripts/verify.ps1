$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (!(Test-Path -LiteralPath $compiler)) { throw 'The .NET Framework C# compiler is required.' }

$outputDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ('VictusDeck-check-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $outputDirectory | Out-Null
$testExecutable = Join-Path $outputDirectory 'VictusDeck.SmokeTests.exe'
& $compiler /nologo /target:exe /main:SmokeTests "/out:$testExecutable" /r:System.dll /r:System.Core.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll (Join-Path $root 'VictusDeck.cs') (Join-Path $root 'tests\SmokeTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Smoke-test compilation failed.' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Smoke checks failed.' }

$manifest = New-Object System.Xml.XmlDocument
$manifest.Load((Join-Path $root 'app.manifest'))
$level = $manifest.SelectSingleNode("//*[local-name()='requestedExecutionLevel']")
if ($null -eq $level -or $level.GetAttribute('level') -ne 'requireAdministrator') {
    throw 'The application manifest must request administrator rights.'
}

$checkedLinks = 0
$markdownFiles = @(Join-Path $root 'README.md') + @(Get-ChildItem -LiteralPath $root -Filter '*.md' -File | Where-Object Name -ne 'README.md' | Select-Object -ExpandProperty FullName) + @(Get-ChildItem -LiteralPath (Join-Path $root 'docs') -Filter '*.md' -File -Recurse | Select-Object -ExpandProperty FullName)
foreach ($file in $markdownFiles) {
    $text = [System.IO.File]::ReadAllText($file)
    $references = [regex]::Matches($text, '\]\((?<target>[^)]+)\)|(?:src|href)="(?<target>[^"]+)"')
    foreach ($reference in $references) {
        $target = $reference.Groups['target'].Value
        if ($target -match '^(?:[a-z]+:|#|/)') { continue }
        $path = [Uri]::UnescapeDataString(($target -split '[#?]', 2)[0])
        if ([string]::IsNullOrWhiteSpace($path)) { continue }
        $resolved = Join-Path (Split-Path -Parent $file) $path
        if (!(Test-Path -LiteralPath $resolved)) { throw "Broken local link in ${file}: $target" }
        $checkedLinks++
    }
}
Write-Output "Manifest and $checkedLinks local documentation links verified."
