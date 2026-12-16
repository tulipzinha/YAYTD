$ErrorActionPreference="Stop"; $env:YAYTD_SAMPLE=(Resolve-Path $args[0]).Path; $runner=(Get-ChildItem src-tauri/target/release/build/yaytd -Recurse -Filter "yaytd-*.exe" | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName;
'app,trial,time_ms,output_bytes' | Set-Content bench/media.csv -Encoding ASCII
foreach($trial in 0..4){
 $pair=if($trial%2 -eq 0){'csharp','rust'}else{'rust','csharp'}
 foreach($app in $pair){
  $env:YAYTD_TRIAL="$trial"
  $lines=if($app -eq 'csharp'){& .\bench\Compression.exe $env:YAYTD_SAMPLE $trial}else{$p=Start-Process -FilePath $runner -ArgumentList '--ignored','--nocapture','--test-threads=1','compression_benchmark' -RedirectStandardOutput bench/rust-time.log -RedirectStandardError bench/rust-time.err -WindowStyle Hidden -PassThru -Wait; if($p.ExitCode -ne 0){throw (Get-Content bench/rust-time.err -Raw)};Get-Content bench/rust-time.log}
  if($LASTEXITCODE -ne 0){throw ($lines -join ' ')}
  $row=[regex]::Match(($lines -join ' '),'(rust|csharp),\d+,\d+,\d+').Value
  if(!$row){throw ($lines -join ' ')}
  $row | Add-Content bench/media.csv -Encoding ASCII
  $row
 }
}
