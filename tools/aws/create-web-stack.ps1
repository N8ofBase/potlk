# Creates (or updates) the web demo's home on AWS: tools/aws/potlk-web.yaml in us-east-1.
# Run once from the repo root. It takes 5 to 15 minutes (the certificate and CloudFront are slow the first time).
#   .\tools\aws\create-web-stack.ps1
param(
    [string]$Stack = "potlk-web",
    [string]$Domain = "potlk.prismcortex.net",
    [string]$Zone = "prismcortex.net"
)
$ErrorActionPreference = "Stop"
$zoneId = aws route53 list-hosted-zones-by-name --dns-name $Zone --max-items 1 --query "HostedZones[?Name=='$Zone.'].Id | [0]" --output text
if (-not $zoneId -or $zoneId -eq "None") { throw "No Route 53 hosted zone for $Zone" }
$zoneId = $zoneId -replace "/hostedzone/", ""
Write-Host "Hosted zone $zoneId; creating $Domain (stack $Stack in us-east-1)..."
aws cloudformation deploy --region us-east-1 --stack-name $Stack --template-file "$PSScriptRoot\potlk-web.yaml" `
    --parameter-overrides "DomainName=$Domain" "HostedZoneId=$zoneId" --no-fail-on-empty-changeset
if ($LASTEXITCODE -ne 0) { throw "The stack didn't deploy. See the Events tab for $Stack in the CloudFormation console (us-east-1)." }
aws cloudformation describe-stacks --region us-east-1 --stack-name $Stack --query "Stacks[0].Outputs" --output table
