# Render Deployment

Use this server when the Unity game should call a deployed API instead of a
local `localhost` server.

## Render Blueprint

1. Push this branch to GitHub.
2. In Render, create `New > Blueprint`.
3. Select the GitHub repo and branch that contains `render.yaml`.
4. Leave `Blueprint Path` empty. Render will use `render.yaml` in the repo root.
5. When Render asks for environment variables, set one authentication method:
   - `GEMINI_API_KEY` for a Gemini API key.
   - `GEMINI_SERVICE_ACCOUNT_JSON` for a Google service account JSON value.
   If both are set, the server uses `GEMINI_SERVICE_ACCOUNT_JSON` first.
   Keep `GEMINI_MODEL` as `gemini-3-flash-preview` unless you want to test another Gemini model.
6. Wait for the `myfirst3d-voice-score` web service to finish deploying.
7. Copy the service URL.

After deployment, the health check should show `provider: "gemini"` and
`geminiAuthMode` as either `"api_key"` or `"service_account"`:

```text
https://myfirst3d-voice-score.onrender.com/health
```

The main Unity scoring endpoint should be:

```text
https://myfirst3d-voice-score.onrender.com/api/text-score
```

The WebGL microphone transcription endpoint is:

```text
https://myfirst3d-voice-score.onrender.com/api/transcribe
```

The Momo Talk chatbot endpoint should be:

```text
https://myfirst3d-voice-score.onrender.com/api/momo-talk
```

## Unity Setup

In `VoiceApiClient`, set:

```text
Production Text Score Endpoint Url = https://myfirst3d-voice-score.onrender.com/api/text-score
```

Editor play mode uses the production Render endpoints by default so you can
test without running a local server. Disable `Use Production Endpoint In Editor`
when you want to test a local server:

```text
http://localhost:3000/api/text-score
```

## Note About Free Plan

`render.yaml` currently uses `plan: free` so the first deployment is easy.
For a smoother release, upgrade the Render service later because free services
can sleep when idle.
