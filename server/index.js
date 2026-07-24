import cors from "cors";
import "dotenv/config";
import express from "express";

const app = express();
const port = Number(process.env.PORT ?? 3000);
const geminiApiKey = process.env.GEMINI_API_KEY ?? process.env.GOOGLE_API_KEY;
const geminiModel = process.env.GEMINI_MODEL ?? "gemini-3-flash-preview";
const geminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";

if (!geminiApiKey) {
  console.warn("GEMINI_API_KEY is not set. Requests will fail until the environment is configured.");
}

app.use(cors());
app.use(express.json({ limit: "1mb" }));

app.get("/health", (_req, res) => {
  res.json({
    ok: true,
    provider: "gemini",
    hasGeminiApiKey: Boolean(geminiApiKey),
    geminiModel
  });
});

app.post("/api/text-score", async (req, res) => {
  try {
    const context = readContext(req.body);
    const transcript = String(req.body.transcript ?? "").trim();

    if (!transcript) {
      return res.status(400).json({ error: "transcript is required" });
    }

    const judgement = await judgeTranscript(context, transcript);

    res.json({
      sceneId: context.sceneId,
      transcript,
      score: clampScore(judgement.score),
      reason: judgement.reason
    });
  } catch (error) {
    console.error(error);
    res.status(500).json({
      error: "text_score_failed",
      message: error instanceof Error ? error.message : String(error)
    });
  }
});

async function judgeTranscript(context, transcript) {
  return createGeminiJson({
    input: [
      "You score a player's spoken line in a Korean dating simulation game.",
      "Do not continue the story, change affection, choose endings, or control progression.",
      "Only judge how positively the target character would receive this exact line in the given context.",
      "Return a score from 0.0 to 10.0, where 0 is very harmful and 10 is ideal.",
      "Return the reason in Korean. Be concise.",
      "",
      "Context JSON:",
      JSON.stringify({
        sceneId: context.sceneId,
        speakerName: context.speakerName,
        targetName: context.targetName,
        situation: context.situation,
        npcLine: context.npcLine,
        scoreGuide: context.scoreGuide,
        playerTranscript: transcript,
        scoreScale: {
          "0-2": "Hostile, dismissive, insulting, or harmful.",
          "2-4": "Defensive, avoidant, awkward, or harms the mood.",
          "4-6": "Neutral or mixed; little positive or negative effect.",
          "6-8": "Positive and relevant, but not especially thoughtful.",
          "8-10": "Very fitting, considerate, sincere, and emotionally effective."
        }
      })
    ].join("\n"),
    responseFormat: {
      type: "text",
      mime_type: "application/json",
      schema: {
        type: "object",
        properties: {
          score: {
            type: "number",
            description: "A score from 0.0 to 10.0."
          },
          reason: {
            type: "string",
            description: "A concise Korean explanation."
          }
        },
        required: ["score", "reason"]
      }
    },
    maxOutputTokens: 512
  });
}

async function createGeminiJson({ input, responseFormat, maxOutputTokens }) {
  const outputText = await createGeminiText({
    input,
    responseFormat,
    maxOutputTokens
  });

  try {
    return JSON.parse(outputText);
  } catch (error) {
    throw new Error(`Failed to parse Gemini JSON response: ${error.message}\n${outputText}`);
  }
}

async function createGeminiText({ input, responseFormat, maxOutputTokens }) {
  assertGeminiConfigured();

  const response = await fetch(geminiEndpoint, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "x-goog-api-key": geminiApiKey
    },
    body: JSON.stringify({
      model: geminiModel,
      input,
      response_format: responseFormat,
      store: false,
      generation_config: {
        max_output_tokens: maxOutputTokens,
        thinking_level: "minimal"
      }
    })
  });

  const bodyText = await response.text();
  let body;

  try {
    body = JSON.parse(bodyText);
  } catch {
    body = null;
  }

  if (!response.ok) {
    const message =
      body?.error?.message ??
      body?.message ??
      bodyText ??
      response.statusText;

    throw new Error(`Gemini API ${response.status}: ${message}`);
  }

  const outputText = extractGeminiOutputText(body);
  if (!outputText) {
    throw new Error(`Gemini response did not include text output.\n${bodyText}`);
  }

  return outputText.trim();
}

function extractGeminiOutputText(body) {
  if (typeof body?.output_text === "string") {
    return body.output_text;
  }

  if (typeof body?.outputText === "string") {
    return body.outputText;
  }

  const textBlocks = [];
  for (const step of body?.steps ?? []) {
    if (step?.type !== "model_output") {
      continue;
    }

    for (const content of step.content ?? []) {
      if (content?.type === "text" && typeof content.text === "string") {
        textBlocks.push(content.text);
      }
    }
  }

  return textBlocks.join("\n");
}

function readContext(source) {
  return {
    sceneId: cleanString(source.sceneId, "scene_unknown"),
    situation: cleanString(source.situation, ""),
    npcLine: cleanString(source.npcLine, ""),
    scoreGuide: cleanString(source.scoreGuide, ""),
    speakerName: cleanString(source.speakerName, "Player"),
    targetName: cleanString(source.targetName, "Target")
  };
}

function cleanString(value, fallback) {
  const cleaned = String(value ?? "").trim();
  return cleaned.length > 0 ? cleaned : fallback;
}

function clampScore(value) {
  const number = Number(value);

  if (!Number.isFinite(number)) {
    return 0;
  }

  return Math.max(0, Math.min(10, number));
}

function assertGeminiConfigured() {
  if (!geminiApiKey) {
    throw new Error("GEMINI_API_KEY is not set. Add it to the server environment.");
  }
}

app.listen(port, "0.0.0.0", () => {
  console.log(`Voice score server listening on http://localhost:${port}`);
});
