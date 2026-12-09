#!/usr/bin/env bash
# Y6 nâng cao: so sánh thời gian chạy tuần tự (1 worker) và song song (4 worker).
set -euo pipefail
PROJ="SauceDemo.Tests/SauceDemo.Tests.csproj"
dotnet build "$PROJ" -v q

run() {  # $1 = số worker
  local start end
  start=$(date +%s)
  dotnet test "$PROJ" --no-build -- NUnit.NumberOfTestWorkers="$1" >/dev/null
  end=$(date +%s)
  echo $((end - start))
}

seq_s=$(run 1)
par_s=$(run 4)
echo "Tuan tu  (1 worker) : ${seq_s}s"
echo "Song song (4 worker): ${par_s}s"
awk -v a="$seq_s" -v b="$par_s" 'BEGIN{ if (b>0) printf "Nhanh hon     : %.2fx\n", a/b }'
