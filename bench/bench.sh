#!/usr/bin/env bash
# ベンチを測る. 計測の間だけ、ブーストを切った電源プランに変える（Windows の Git Bash 用）
#
#   bench/bench.sh [--no-build] [--force] [--runs N] [engine ...]            ビルドして全エンジンを測り、グラフを描く
#   bench/bench.sh compare [--force] [--runs N] [--engine NAME] A.exe B.exe  2 つの Player を比べる
#
# 環境変数: UNITY（Unity.exe のパス）、AFFINITY（Player が使う論理コアのマスク）、CORE（計測スレッドを固定する論理コア）
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
state="$root/Build/power-scheme"
# i7-13700H の P コアから、計測するコア 4 と物理コアを共有する 5 を除いたもの
affinity=${AFFINITY:-0xFDF}
core=${CORE:-4}

fail() {
    echo "bench.sh: $*" >&2
    exit 1
}

scheme_id() {
    LC_ALL=C grep -aoiE '[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}' | head -n 1
}

# 強制終了で戻せなかったときも、次の起動で戻せるように、元のプランをファイルに残す
restore_power() {
    [[ -f $state ]] || return 0
    local original temporary
    read -r original temporary < "$state"
    powercfg -setactive "$original"
    powercfg -delete "$temporary"
    rm "$state"
    echo "power plan restored"
}

fix_clock() {
    local original temporary
    original=$(powercfg -getactivescheme | scheme_id)
    temporary=$(powercfg -duplicatescheme "$original" | scheme_id)
    [[ -n $original && -n $temporary ]] || fail "cannot copy the power plan"
    echo "$original $temporary" > "$state"
    powercfg -changename "$temporary" kodama-bench
    powercfg -setacvalueindex "$temporary" SUB_PROCESSOR PERFBOOSTMODE 0
    powercfg -setacvalueindex "$temporary" SUB_PROCESSOR PROCTHROTTLEMIN 100
    powercfg -setacvalueindex "$temporary" SUB_PROCESSOR PROCTHROTTLEMAX 100
    powercfg -setactive "$temporary"
    sleep 3
}

check_machine() {
    powershell -NoProfile -Command '
        $battery = Get-CimInstance Win32_Battery
        if ($battery -and -not ($battery | Where-Object BatteryStatus -ne 1)) { "running on battery"; exit 1 }
        $seconds = 3
        $before = @{}
        Get-Process | ForEach-Object { $before[$_.Id] = $_.CPU }
        Start-Sleep $seconds
        $busy = Get-Process | Where-Object { $_.Id -ne $PID -and $_.Id -ne 0 -and $before.ContainsKey($_.Id) } |
            ForEach-Object { [pscustomobject]@{ Name = $_.Name; Cores = ($_.CPU - $before[$_.Id]) / $seconds } } |
            Group-Object Name | ForEach-Object { [pscustomobject]@{ Name = $_.Name; Cores = ($_.Group | Measure-Object Cores -Sum).Sum } }
        $total = ($busy | Measure-Object Cores -Sum).Sum
        if ($total -gt 0.5) {
            "other processes are using {0:0.00} cores:" -f $total
            $busy | Sort-Object Cores -Descending | Select-Object -First 8 | ForEach-Object { "  {0,5:0.00}  {1}" -f $_.Cores, $_.Name }
            exit 1
        }' || [[ -n $force ]] || fail "close them, or pass --force"
}

find_unity() {
    local version
    version=$(sed -n 's/^m_EditorVersion: *//p' "$root/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
    echo "${UNITY:-C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe}"
}

command=run
if [[ ${1:-} == compare ]]; then
    command=compare
    shift
fi

force=
is_building=1
arguments=()
for argument in "$@"; do
    case $argument in
        --force) force=1 ;;
        --no-build) is_building= ;;
        -h | --help) sed -n '2,7s/^# \{0,1\}//p' "${BASH_SOURCE[0]}"; exit ;;
        *) arguments+=("$argument") ;;
    esac
done

mkdir -p "$root/Build"
restore_power
if [[ $command == run && -n $is_building ]]; then
    unity=$(find_unity)
    [[ -f $unity ]] || fail "Unity not found: $unity (set UNITY)"
    python "$root/run.py" --build "$unity"
fi

check_machine
trap restore_power EXIT
trap 'exit 130' INT TERM HUP
fix_clock
python "$root/$command.py" --affinity "$affinity" --core "$core" ${arguments[@]+"${arguments[@]}"}
restore_power

if [[ $command == run ]]; then
    python "$root/plot.py"
fi
