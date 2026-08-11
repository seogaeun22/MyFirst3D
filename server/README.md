# Voice Score Server

Local server for testing Gemini AI scoring.

Unity sends WebGL microphone WAV data to this server for Gemini transcription,
then sends the transcript and scene context for scoring. The server exposes
`/api/transcribe`, `/api/text-score`, and `/api/momo-talk`.

## Setup

```powershell
cd server
npm install
Copy-Item .env.example .env
```

Open `.env` and set one authentication method.

API key:

```env
GEMINI_API_KEY=your_gemini_api_key_here
GEMINI_MODEL=gemini-3-flash-preview
```

Service account JSON:

```env
GEMINI_SERVICE_ACCOUNT_JSON={"type":"service_account","project_id":"..."}
GEMINI_MODEL=gemini-3-flash-preview
```

Do not commit real credentials. If a service account private key was shared in
chat or source control, delete that key in Google Cloud and create a new one.

## Run

Keep this terminal open while testing in Unity:

```powershell
npm.cmd start
```

Health check:

```powershell
Invoke-RestMethod http://localhost:3000/health
```

Gemini STT test with a PCM WAV file:

```powershell
$body = @{
  audio = [Convert]::ToBase64String([IO.File]::ReadAllBytes("sample.wav"))
  mimeType = "audio/wav"
  language = "ko"
} | ConvertTo-Json

Invoke-RestMethod `
  -Uri http://localhost:3000/api/transcribe `
  -Method Post `
  -ContentType "application/json" `
  -Body $body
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
  "score": 8.4
}
```

Momo Talk chatbot endpoint:

```powershell
$body = @{
  playerName = "현빈"
  message = "가은씨 오늘 기획 같이 정리해볼까요?"
  totalScore = 0
  history = @(
    @{ role = "gaeun"; text = "오늘도 잘 부탁드려요!" }
  )
} | ConvertTo-Json -Depth 8

Invoke-RestMethod `
  -Uri http://localhost:3000/api/momo-talk `
  -Method Post `
  -ContentType "application/json" `
  -Body $body
```

Expected response shape:

```json
{
  "score": 8.1,
  "reply": "좋아요! 그럼 큰 흐름부터 같이 잡아볼까요?"
}
```

For Render deployment, see `DEPLOYMENT.md`.
