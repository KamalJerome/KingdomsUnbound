param(
    [switch]$BuildWindows,
    [string]$OutputPath = 'Builds/Phase 1/KingdomsUnbound.exe'
)

$ErrorActionPreference = 'Stop'
$projectPath = Split-Path -Parent $PSScriptRoot
$pipelineArguments = @('--project-path', $projectPath, '--caller', 'plugin', '--skill', 'unity-pipeline')

function Invoke-Pipeline {
    param([string[]]$Arguments)
    $output = & unity command @Arguments @pipelineArguments --format json
    if ($LASTEXITCODE -ne 0 -and -not $output) {
        throw "Unity Pipeline command failed ($LASTEXITCODE). $($Arguments -join ' ')"
    }
    if ($output) { return ($output | Out-String | ConvertFrom-Json) }
}

function Wait-Pipeline {
    param([string[]]$Arguments, [int]$TimeoutSeconds)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        try { $status = Invoke-Pipeline $Arguments } catch { $status = $null }
        if ($status.status -in 'completed', 'failed', 'interrupted', 'cancelled', 'error') { return $status }
        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $deadline)
    throw "Timed out waiting for Unity. $($Arguments -join ' ')"
}

$editor = Invoke-Pipeline @('editor', 'status')
if ($editor.playMode -ne 'stopped' -or $editor.compiling) {
    throw 'Open the project in Unity Edit Mode and wait for it to finish compiling before running validation.'
}
$sceneOverride = Invoke-Pipeline @('script', 'eval', '--code',
    'return UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene);')
try {
    if ($sceneOverride) {
        Invoke-Pipeline @('script', 'eval', '--code', 'UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null;') | Out-Null
    }
    Invoke-Pipeline @('test', 'run', '--mode', 'all', '--async-tests', 'true') | Out-Null
    $tests = Wait-Pipeline @('test', 'status', '--detail', 'failures') 240
    if ($tests.status -ne 'completed' -or $tests.summary.failed -gt 0 -or $tests.summary.passed -le 0) {
        $tests | ConvertTo-Json -Depth 8
        throw 'Unity validation failed.'
    }
    "Unity validation passed ($($tests.summary.passed)/$($tests.summary.total))."
}
finally {
    if ($sceneOverride) {
        $sceneLiteral = ConvertTo-Json -InputObject ([string]$sceneOverride) -Compress
        $restore = "UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>($sceneLiteral);"
        Invoke-Pipeline @('script', 'eval', '--code', $restore) | Out-Null
    }
}

if ($BuildWindows) {
    Invoke-Pipeline @('build', 'run', '--target', 'StandaloneWindows64', '--output-path', $OutputPath, '--confirm') | Out-Null
    $build = Wait-Pipeline @('build', 'status') 1200
    if ($build.result -ne 'Succeeded') {
        $build.errors | ConvertTo-Json -Depth 6
        throw "Unity Windows build failed ($($build.result))."
    }
    "Windows build ready at $($build.outputPath)"
}
