# Uploads the Unity web build to potlk.prismcortex.net and clears CloudFront's copies.
# Build first (Light Keeper -> Build Web Demo), then from the repo root:
#   .\tools\aws\deploy-web.ps1
# Unity's Brotli files (*.br) need Content-Encoding: br and their real type, or the browser can't run them.
param(
    [string]$Build = "$PSScriptRoot\..\..\PathOfTheLightKeeper\Builds\WebGL",
    [string]$Stack = "potlk-web"
)
$ErrorActionPreference = "Stop"
$Build = (Resolve-Path $Build).Path
if (-not (Test-Path "$Build\index.html")) { throw "No web build in $Build. Build it first: Light Keeper -> Build Web Demo." }

function Get-Output($key) { aws cloudformation describe-stacks --region us-east-1 --stack-name $Stack --query "Stacks[0].Outputs[?OutputKey=='$key'].OutputValue | [0]" --output text }
$bucket = Get-Output "BucketName"; $dist = Get-Output "DistributionId"; $url = Get-Output "Url"
if (-not $bucket -or $bucket -eq "None") { throw "No stack $Stack yet. Run tools\aws\create-web-stack.ps1 first." }

# 1. Everything, removing files the new build no longer has
aws s3 sync $Build "s3://$bucket" --delete --only-show-errors
if ($LASTEXITCODE -ne 0) { throw "Upload failed" }

# 2. The compressed files again, with the headers Unity needs
$types = @{ ".wasm" = "application/wasm"; ".js" = "application/javascript"; ".data" = "application/octet-stream"; ".json" = "application/json"; ".symbols.json" = "application/json" }
Get-ChildItem $Build -Recurse -File | Where-Object { $_.Extension -in ".br", ".gz" } | ForEach-Object {
    $enc = if ($_.Extension -eq ".br") { "br" } else { "gzip" }
    $inner = [IO.Path]::GetExtension([IO.Path]::GetFileNameWithoutExtension($_.Name))
    $type = if ($types.ContainsKey($inner)) { $types[$inner] } else { "application/octet-stream" }
    $key = $_.FullName.Substring($Build.Length + 1).Replace("\", "/")
    aws s3 cp $_.FullName "s3://$bucket/$key" --content-encoding $enc --content-type $type --cache-control "public, max-age=31536000, immutable" --only-show-errors
    if ($LASTEXITCODE -ne 0) { throw "Upload failed: $key" }
}

# 3. The page itself: always checked fresh, so a new build shows up right away
aws s3 cp "$Build\index.html" "s3://$bucket/index.html" --content-type "text/html; charset=utf-8" --cache-control "no-cache" --only-show-errors

# 4. Clear CloudFront's copies
aws cloudfront create-invalidation --distribution-id $dist --paths "/*" --query "Invalidation.Id" --output text | Out-Null
Write-Host "Done. It's live in a minute or two at $url"
