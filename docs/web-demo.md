# The web demo: potlk.prismcortex.net

The game runs in the browser as a Unity WebGL build. It is hosted on AWS: a private S3 bucket that only CloudFront can read, with CloudFront serving it over HTTPS at **https://potlk.prismcortex.net**. DNS is in Route 53 (the prismcortex.net hosted zone).

| File | What it does |
|---|---|
| `tools/aws/potlk-web.yaml` | The CloudFormation stack: bucket, CloudFront, the certificate (checked through Route 53 by itself), and the A/AAAA records |
| `tools/aws/create-web-stack.ps1` | Creates or updates the stack `potlk-web` in us-east-1 |
| `tools/aws/deploy-web.ps1` | Uploads a build with the headers Unity needs, then clears CloudFront's copies |
| `Editor/WebDemoBuilder.cs` | Light Keeper → Build Web Demo: Brotli, hashed file names, into `PathOfTheLightKeeper/Builds/WebGL` |
| `Game/Story/Plugins/SaveSync.jslib` | Pushes the save into the browser's storage after each save, so it is there next visit |

## Once: create the home (5 to 15 minutes)
From the repo root in PowerShell:
```powershell
.\tools\aws\create-web-stack.ps1
```
It finds the hosted zone, then makes the bucket, certificate, CloudFront and DNS. Cost for a small demo is usually under a dollar a month (CloudFront's free tier covers 1 TB of downloads a month).

## Each release
1. In Unity: **Light Keeper → Build Web Demo** (the first time, Unity switches the project to WebGL, which takes a while). Or with the Editor closed:
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe" -batchmode -quit -projectPath .\PathOfTheLightKeeper -buildTarget WebGL -executeMethod LightKeeper.EditorTools.WebDemoBuilder.BuildBatch -logFile .\TestResults\webbuild.log
   ```
2. Upload:
   ```powershell
   .\tools\aws\deploy-web.ps1
   ```
3. Open https://potlk.prismcortex.net in a fresh tab.

## Good to know
- The build has the opening, Castle Comet, Farluck Farm and the fight scene (`Sparring3v3_Prototype`). CastleTalk and the old sample scenes stay out.
- Saves are per browser. Clearing site data starts the game over.
- Unity's `.br` files must arrive with `Content-Encoding: br` and their real type (`application/wasm` for the code). `deploy-web.ps1` sets both; uploading by hand in the console will break the page.
- The page is checked fresh on each visit (`no-cache`), and the hashed build files are cached for a year, so a new upload shows up right away.
- To take it down: delete the stack `potlk-web` in CloudFormation (us-east-1), after emptying the bucket.
- Desktop browsers are the target. Phones may run it, but slowly.
