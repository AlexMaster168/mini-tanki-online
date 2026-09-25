param([switch]$Editor)

# Автозапуск Mini Tanki: находит Unity, создаёт проект, собирает игру и запускает.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$root   = $PSScriptRoot
$proj   = Join-Path $root 'UnityProject'
$src    = Join-Path $root 'UnityTanki\Assets'
$exe    = Join-Path $proj 'Build\MiniTanki.exe'
$hint   = Join-Path $root 'unity_path.txt'

function Say($t, $c = 'Cyan') { Write-Host $t -ForegroundColor $c }
function Fail($t) { Write-Host ''; Write-Host $t -ForegroundColor Red; Write-Host ''; Read-Host 'Нажми Enter, чтобы закрыть' | Out-Null; exit 1 }

# --- быстрый путь: билд уже свежий -> просто запускаем
if (-not $Editor -and (Test-Path $exe)) {
    $newest = Get-ChildItem $src -Recurse -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ((Get-Item $exe).LastWriteTime -gt $newest.LastWriteTime) {
        Say 'Билд свежий, запускаю игру...' 'Green'
        Start-Process $exe
        exit 0
    }
}

# --- поиск Unity.exe
function Find-Unity {
    if ($env:UNITY_EXE -and (Test-Path $env:UNITY_EXE)) { return $env:UNITY_EXE }
    if (Test-Path $hint) {
        $p = (Get-Content $hint -Raw).Trim().Trim('"')
        if ($p -and (Test-Path $p)) { return $p }
    }
    $roots = New-Object System.Collections.Generic.List[string]
    $roots.Add("$env:ProgramFiles\Unity\Hub\Editor")
    if (${env:ProgramFiles(x86)}) { $roots.Add("${env:ProgramFiles(x86)}\Unity\Hub\Editor") }
    foreach ($d in (Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Root -match '^[A-Z]:\\$' })) {
        $r = $d.Root
        $roots.Add("${r}Unity\Hub\Editor"); $roots.Add("${r}Program Files\Unity\Hub\Editor"); $roots.Add("${r}Unity\Editor")
    }
    $sec = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $sec) {
        try { $j = (Get-Content $sec -Raw | ConvertFrom-Json); if ($j) { $roots.Add([string]$j) } } catch {}
    }
    $found = @()
    foreach ($r in ($roots | Select-Object -Unique)) {
        if (-not (Test-Path $r)) { continue }
        $direct = Join-Path $r 'Editor\Unity.exe'
        if (Test-Path $direct) { $found += [pscustomobject]@{ V = '0'; P = $direct } }
        foreach ($v in (Get-ChildItem $r -Directory -ErrorAction SilentlyContinue)) {
            $p = Join-Path $v.FullName 'Editor\Unity.exe'
            if (Test-Path $p) { $found += [pscustomobject]@{ V = $v.Name; P = $p } }
        }
    }
    if ($found.Count -eq 0) { return $null }
    return ($found | Sort-Object { $_.V } -Descending | Select-Object -First 1).P
}

$unity = Find-Unity
if (-not $unity) {
    Fail @"
Не нашёл Unity на этом компьютере.

Что сделать:
  1) Поставь Unity Hub и любой редактор Unity 2021.3 или новее
     (при установке отметь модуль Windows Build Support (Mono)).
  2) Если Unity стоит в нестандартном месте - создай файл unity_path.txt рядом с этим скриптом
     и впиши в него полный путь до Unity.exe, например:
     D:\Unity\2022.3.20f1\Editor\Unity.exe
"@
}
Say "Unity: $unity"

# --- проект
if (-not (Test-Path (Join-Path $proj 'ProjectSettings'))) {
    Say 'Создаю Unity-проект (первый раз, ~1-2 минуты)...'
    $p = Start-Process $unity -ArgumentList '-batchmode', '-nographics', '-quit', '-createProject', "`"$proj`"", '-logFile', "`"$root\unity-create.log`"" -Wait -PassThru
    if (-not (Test-Path (Join-Path $proj 'ProjectSettings'))) {
        Fail "Не удалось создать проект (код $($p.ExitCode)). Лог: unity-create.log`nЧаще всего причина - не активирована лицензия: открой Unity Hub, войди в аккаунт и активируй Personal-лицензию."
    }
}

# --- синхронизация скриптов
Say 'Копирую скрипты в проект...'
foreach ($d in 'Scripts', 'Editor', 'Resources') {
    $from = Join-Path $src $d
    $to = Join-Path $proj "Assets\$d"
    robocopy $from $to /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
}

if ($Editor) {
    Say 'Открываю проект в редакторе Unity (открой любую сцену и нажми Play)...' 'Green'
    Start-Process $unity -ArgumentList '-projectPath', "`"$proj`""
    exit 0
}

# --- сборка
Say 'Собираю игру (первый раз 2-5 минут, дальше быстрее)...'
$log = Join-Path $root 'unity-build.log'
$p = Start-Process $unity -ArgumentList '-batchmode', '-nographics', '-projectPath', "`"$proj`"", '-executeMethod', 'BuildGame.Build', '-logFile', "`"$log`"" -Wait -PassThru
if ($p.ExitCode -ne 0 -or -not (Test-Path $exe)) {
    Say 'Сборка не удалась. Ошибки из лога:' 'Yellow'
    if (Test-Path $log) {
        $errs = Select-String -Path $log -Pattern 'error CS|Build Player|No valid Windows|module|license|Licensing' | Select-Object -Last 15
        $errs | ForEach-Object { Write-Host $_.Line -ForegroundColor Yellow }
    }
    Fail "Полный лог: $log`nЕсли пишет про модуль - установи Windows Build Support (Mono) через Unity Hub -> Installs -> Add modules.`nМожно ещё запустить OPEN_IN_UNITY.bat и нажать Play прямо в редакторе."
}

Say 'Готово! Запускаю игру...' 'Green'
Start-Process $exe
