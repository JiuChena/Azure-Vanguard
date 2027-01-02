# 在一次性空工程中按独立目录导入框架。仅复制框架及声明的技术依赖。
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $UnityEditor
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$editor = (Resolve-Path -LiteralPath $UnityEditor).Path
$source = Join-Path $root 'Assets/Scripts/CSharp/Core'
$manifest = Get-Content -Raw -LiteralPath (Join-Path $root 'Packages/manifest.json') | ConvertFrom-Json
$dependencies = [ordered]@{}
foreach ($name in @('addressables', 'cinemachine', 'timeline', 'ugui', 'modules.physics', 'modules.imgui', 'modules.ui')) {
    $id = "com.unity.$name"
    $version = $manifest.dependencies.$id
    if (-not $version) { throw "缺少依赖 $id" }
    $dependencies[$id] = $version
}

# 每次创建独立的临时目录，避免复用旧项目的缓存和包。失败时保留日志。
$tempRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$name = "UnityCoreCheck_" + [guid]::NewGuid().ToString('N')
$project = Join-Path $tempRoot $name
$log = Join-Path $tempRoot "$name.log"
New-Item -ItemType Directory -Path $project | Out-Null
try {
    foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
        New-Item -ItemType Directory -Path (Join-Path $project $folder) | Out-Null
    }
    Copy-Item -LiteralPath $source -Destination (Join-Path $project 'Assets/Core') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'Assets/Plugins/MessagePack') -Destination (Join-Path $project 'Assets/MessagePack') -Recurse
    Copy-Item -LiteralPath (Join-Path $root 'ProjectSettings/ProjectVersion.txt') -Destination (Join-Path $project 'ProjectSettings')
    $json = @{dependencies = $dependencies} | ConvertTo-Json
    [IO.File]::WriteAllText((Join-Path $project 'Packages/manifest.json'), $json)

    $arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $project + '"'), '-logFile', ('"' + $log + '"'))
    $process = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) {
        Get-Content -LiteralPath $log -Tail 30
        throw "独立工程编译失败，退出码 $($process.ExitCode)。日志 $log"
    }
    foreach ($assembly in @('Core.Runtime', 'Core.Editor')) {
        $dll = Join-Path $project "Library/ScriptAssemblies/$assembly.dll"
        if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "未生成 $assembly。日志 $log" }
        Write-Output "$assembly OK"
    }
    Write-Output "独立编译通过。日志 $log"
}
finally {
    # 只回收本次创建的临时工程，不触碰来源工程或同名链接。
    $resolved = (Resolve-Path -LiteralPath $project).Path
    if ($resolved -eq $project -and (Split-Path -Leaf $resolved) -eq $name -and
        -not ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
