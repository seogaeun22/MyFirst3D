# Voice Score Server

Local server for testing Gemini AI scoring.

Unity can run speech-to-text locally, then send the transcript and scene
context to this server. The server scores the player's free-form line and
returns JSON. This server does not perform speech-to-text in the current Unity
flow; it only exposes `/api/text-score`.

## Setup

```powershell
cd server
npm install
Copy-Item .env.example .env
```

Open `.env` and set:

```env
GEMINI_API_KEY=your_gemini_api_key_here
GEMINI_MODEL=gemini-3-flash-preview
```

## Run

Keep this terminal open while testing in Unity:

```powershell
npm.cmd start
```

Health check:

```powershell
Invoke-RestMethod http://localhost:3000/health
```

## Test Without Unity

```powershell
$body = @{
  sceneId = "night_walk_01"
  situation = "Night walk scene where Gaeun tells Hyunbin he does not need to carry everything alone."
  npcLine = "Do not avoid it today."
  scoreGuide = "High score if the player honestly accepts help. Low score if the player avoids the moment or brings up Minyong out of jealousy."
  transcript = "I will tell you when I am stuck. I will try not to solve everything alone."
} | ConvertTo-Json

Invoke-RestMethod `
  -Uri http://localhost:3000/api/text-score `
  -Method Post `
  -ContentType "application/json" `
  -Body $body
```

Expected response shape:

```json
{
  "sceneId": "night_walk_01",
  "transcript": "I will tell you when I am stuck. I will try not to solve everything alone.",
  "score": 8.4,
  "reason": "The line accepts Gaeun's advice and fits the current situation well."
}
```

For Render deployment, see `DEPLOYMENT.md`.
