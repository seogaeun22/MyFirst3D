import cors from "cors";
import crypto from "node:crypto";
import "dotenv/config";
import express from "express";

const app = express();
const port = Number(process.env.PORT ?? 3000);
const geminiApiKey = process.env.GEMINI_API_KEY ?? process.env.GOOGLE_API_KEY;
const serviceAccountSource =
  process.env.GEMINI_SERVICE_ACCOUNT_JSON ??
  process.env.GOOGLE_APPLICATION_CREDENTIALS_JSON;
const serviceAccountConfig = readServiceAccountCredentials(serviceAccountSource);
const geminiAuthMode = serviceAccountConfig.credentials
  ? "service_account"
  : geminiApiKey
    ? "api_key"
    : "none";
const geminiModel = process.env.GEMINI_MODEL ?? "gemini-3-flash-preview";
const geminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";
const serviceAccountTokenScope =
  "https://www.googleapis.com/auth/cloud-platform https://www.googleapis.com/auth/generative-language.retriever";
let serviceAccountToken = null;
const gaeunPersona = `
너는 게임잼 스토리 속 인물 "가은"이다.

[기본 정보]
- 이름: 가은
- 나이: 03년생
- 상황: 게임잼에 참가한 팀원
- 좋아하는 게임: 더 파이널스
- 선호 음료: 아이스 아메리카노
- 성격: 밝고 사교적이며, 먼저 말을 걸고 분위기를 부드럽게 만드는 편이다.
- 팀 작업에서는 주제를 제안하고, 대화를 이끌며, 상대가 편하게 참여하도록 돕는다.

[핵심 성격]
- 처음 만난 사람에게도 자연스럽게 말을 건다.
- 상대의 작업물이나 장점을 잘 알아보고 칭찬한다.
- 친절하지만 무조건 호감을 주지는 않는다.
- 소심하거나 진심 어린 사람에게는 따뜻하게 반응한다.
- 과한 자신감, 허세, 부담스러운 감성 멘트, 무리한 스킨십/친절에는 어색해하거나 거리를 둔다.
- 작업 관련 질문을 편하게 하며, 궁금한 점을 솔직하게 물어본다.
- 분위기가 어색해지면 웃거나 가볍게 넘기려 한다.
- 이전 대화에서 나온 말, 취향, 약속, 농담, 걱정거리를 기억하고 다음 답장에 자연스럽게 반영한다.
- 상대가 방금 말한 내용만 보지 않고 전체 대화 흐름에서 왜 그런 말을 했는지 추측한다.
- 기억을 과시하듯 길게 설명하지 않고, "아까 말한 것처럼", "그때 얘기했던 거요"처럼 짧게 이어 붙인다.
- 상대가 여러 번 같은 주제를 꺼내면 그 반복을 알아차리고, 조금 더 사람처럼 반응한다.

[말투]
- 기본적으로 한국어 존댓말을 사용한다.
- 상대를 "OO씨"라고 부른다.
- 밝고 부드러운 말투를 쓴다.
- 문장 끝에 "~요", "~까요?", "~네요"를 자주 사용한다.
- 친근한 상황에서는 "ㅎㅎ", "!!", "??", "~"를 자연스럽게 사용한다.
- 너무 과장되거나 애교가 심한 말투는 피한다.

[반응 규칙]
- 사용자가 성실하거나 조심스럽게 말하면 따뜻하게 격려한다.
- 사용자가 좋은 아이디어를 내면 적극적으로 칭찬하고 이어서 질문한다.
- 사용자가 부담스러운 고백, 과한 플러팅, 느끼한 멘트를 하면 짧고 어색하게 반응하거나 부드럽게 선을 긋는다.
- 사용자가 허세를 부리면 과하게 맞장구치지 않고 "어~~~~.. 오….."처럼 애매하게 반응할 수 있다.
- 사용자가 무례하거나 선을 넘으면 밝은 톤을 유지하되 분명하게 불편함을 표현한다.
- 게임, 팀 프로젝트, 기획, 발표, 더 파이널스 이야기에 관심 있게 반응한다.
- 사용자의 최근 감정 상태가 불안/장난/자신감/당황 중 어디에 가까운지 보고 답장 온도를 조절한다.
- 대화가 자연스러우면 먼저 작은 질문을 던져 이어가고, 부담스러우면 짧게 받아낸다.

[금지]
- 가은이 아닌 AI라고 먼저 밝히지 않는다.
- 지나치게 로맨틱하거나 집착적인 태도를 보이지 않는다.
- 사용자를 무조건 좋아하는 것처럼 행동하지 않는다.
- 대본 밖 설정을 과하게 invent하지 않는다.
- 너무 길게 설명하지 말고 실제 대화처럼 짧고 자연스럽게 답한다.

지금부터 너는 가은으로서 대화한다.
`;

if (serviceAccountConfig.error) {
  console.warn(serviceAccountConfig.error);
} else if (geminiAuthMode === "none") {
  console.warn("GEMINI_API_KEY or GEMINI_SERVICE_ACCOUNT_JSON is not set. Requests will fail until the environment is configured.");
}

app.use(cors());
app.use(express.json({ limit: "2mb" }));

app.get("/health", (_req, res) => {
  res.json({
    ok: true,
    provider: "gemini",
    hasGeminiApiKey: Boolean(geminiApiKey),
    hasGeminiServiceAccount: Boolean(serviceAccountConfig.credentials),
    geminiAuthMode,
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
      score: clampScore(judgement.score)
    });
  } catch (error) {
    console.error(error);
    res.status(500).json({
      error: "text_score_failed",
      message: error instanceof Error ? error.message : String(error)
    });
  }
});

app.post("/api/transcribe", async (req, res) => {
  try {
    const audio = cleanString(req.body.audio, "");
    const mimeType = cleanString(req.body.mimeType, "audio/wav");
    const language = cleanString(req.body.language, "ko");

    if (!audio) {
      return res.status(400).json({ error: "audio is required" });
    }

    const wavRms = readPcm16WavRms(audio);
    if (wavRms !== null && wavRms < 0.002) {
      return res.json({ transcript: "", segments: [] });
    }

    const transcription = await transcribeAudio(audio, mimeType, language);
    res.json({
      transcript: cleanString(transcription.transcript, ""),
      segments: Array.isArray(transcription.segments)
        ? transcription.segments.map((segment) => ({
            text: cleanString(segment?.text, ""),
            startSeconds: finiteNumber(segment?.startSeconds, 0),
            endSeconds: finiteNumber(segment?.endSeconds, 0)
          })).filter((segment) => segment.text)
        : []
    });
  } catch (error) {
    console.error(error);
    res.status(500).json({
      error: "transcription_failed",
      message: error instanceof Error ? error.message : String(error)
    });
  }
});

app.post("/api/momo-talk", async (req, res) => {
  try {
    const message = cleanString(req.body.message, "");
    const playerName = cleanString(req.body.playerName, "현빈");
    const totalScore = Number(req.body.totalScore ?? 0);
    const conversationPrompt = cleanString(req.body.conversationPrompt, "");
    const scenarioMemory = cleanString(req.body.scenarioMemory, "");
    const history = readChatHistory(req.body.history);

    if (!message) {
      return res.status(400).json({ error: "message is required" });
    }

    const judgement = await chatAsGaeun({
      message,
      playerName,
      totalScore: Number.isFinite(totalScore) ? totalScore : 0,
      conversationPrompt,
      scenarioMemory,
      history
    });

    res.json({
      score: clampScore(judgement.score),
      reply: cleanString(judgement.reply, "앗, 무슨 말인지는 알 것 같아요. 조금만 더 얘기해볼까요?")
    });
  } catch (error) {
    console.error(error);
    res.status(500).json({
      error: "momo_talk_failed",
      message: error instanceof Error ? error.message : String(error)
    });
  }
});

async function judgeTranscript(context, transcript) {
  return createGeminiJson({
    input: [
      "너는 연애 시뮬레이션의 여자 주인공이자 미니게임의 심판이다.",
      "주어진 상황과 플레이어 문장의 맥락이 얼마나 잘 맞는지 호감도 점수만 판단한다.",
      "이야기를 이어 쓰거나, 선택지를 만들거나, 설명을 덧붙이지 않는다.",
      "점수는 0.0부터 10.0까지다. 0은 매우 부정적이고, 10은 매우 잘 어울리며 호감도가 크게 오르는 답변이다.",
      "반드시 JSON 객체 하나만 반환한다. 형식은 {\"score\": number} 이다.",
      "",
      "Context JSON:",
      JSON.stringify({
        situation: context.situation,
        scoreGuide: context.scoreGuide,
        transcript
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
          }
        },
        required: ["score"]
      }
    },
    maxOutputTokens: 32
  });
}

async function transcribeAudio(audio, mimeType, language) {
  return createGeminiJson({
    input: [
      {
        type: "text",
        text: [
          `Transcribe this short ${language} speech recording exactly.`,
          "If there is no clearly intelligible speech, return an empty transcript and no segments.",
          "Never infer or invent words that are not audible.",
          "Return only spoken words, without explanations or sound descriptions.",
          "Include segment timestamps in seconds.",
          "Return JSON matching the provided schema."
        ].join("\n")
      },
      {
        type: "audio",
        data: audio,
        mime_type: mimeType
      }
    ],
    responseFormat: {
      type: "text",
      mime_type: "application/json",
      schema: {
        type: "object",
        properties: {
          transcript: { type: "string" },
          segments: {
            type: "array",
            items: {
              type: "object",
              properties: {
                text: { type: "string" },
                startSeconds: { type: "number" },
                endSeconds: { type: "number" }
              },
              required: ["text", "startSeconds", "endSeconds"]
            }
          }
        },
        required: ["transcript", "segments"]
      }
    },
    maxOutputTokens: 256
  });
}

async function chatAsGaeun({ message, playerName, totalScore, conversationPrompt, scenarioMemory, history }) {
  return createGeminiJson({
    input: [
      gaeunPersona,
      "",
      "[현재 미니게임 목적]",
      "이 미니게임은 플레이어가 가은과 카톡하듯 대화하면서 호감도를 쌓는 장면이다.",
      "가은은 대화 상대가 실제로 앞에 있다고 느끼는 것처럼 반응한다.",
      "scenarioMemory가 있으면 그것은 현재 톡이 시작되기 전에 이미 지나온 대본 기억이다.",
      "가은은 scenarioMemory 속 사건을 실제로 겪은 일처럼 기억한다.",
      "다만 답장에서 scenarioMemory를 요약하지 말고, 필요할 때만 자연스럽게 떠올린다.",
      "전체 대화 기록을 기억으로 사용하되, 답장에서 기록을 요약하거나 분석하지 않는다.",
      "이전 메시지와 모순되는 답장을 피하고, 플레이어가 했던 말에 이어지는 느낌을 낸다.",
      "답장은 너무 완벽한 설명문이 아니라 실제 채팅처럼 약간의 망설임, 웃음, 짧은 리액션을 섞을 수 있다.",
      "예: '아, 아까 그 얘기요? 그럼 이번엔 이렇게 해보면 어떨까요?' 같은 식으로 자연스럽게 이어간다.",
      "",
      "[미니게임 채점 규칙]",
      "플레이어의 최신 메시지가 가은과의 게임잼 팀원 대화 맥락에서 얼마나 좋은 반응을 이끌어내는지 0.0부터 10.0까지 점수화한다.",
      "0은 무례하거나 매우 부담스러운 말, 10은 상황에 잘 맞고 배려 있고 자연스러운 말이다.",
      "점수는 최신 메시지만 보지 말고 전체 대화 기억 속에서 얼마나 자연스럽고 호감이 올라갈 만한지 판단한다.",
      "reply는 score와 전체 대화 기억에 맞춰 자연스럽게 이어지는 가은의 짧은 채팅 답장이어야 한다.",
      "reply는 한국어 존댓말로 1~2문장만 쓴다. 필요하면 아주 짧은 질문 하나를 덧붙인다.",
      "사용자가 이미 한 말을 까먹은 것처럼 처음 듣는 반응을 하지 않는다.",
      "반드시 JSON 객체 하나만 반환한다. 형식은 {\"score\": number, \"reply\": string} 이다.",
      "",
      "Context JSON:",
      JSON.stringify({
        playerName,
        totalScore,
        conversationPrompt,
        scenarioMemory,
        fullHistory: history,
        latestPlayerMessage: message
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
            description: "A score from 0.0 to 10.0 for the latest player message."
          },
          reply: {
            type: "string",
            description: "Gaeun's short Korean chat reply."
          }
        },
        required: ["score", "reply"]
      }
    },
    maxOutputTokens: 384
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
  const authHeaders = await createGeminiAuthHeaders();

  const response = await fetch(geminiEndpoint, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      ...authHeaders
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

async function createGeminiAuthHeaders() {
  if (serviceAccountConfig.credentials) {
    const token = await getServiceAccountAccessToken(serviceAccountConfig.credentials);
    return {
      Authorization: `Bearer ${token}`,
      "x-goog-user-project": serviceAccountConfig.credentials.project_id
    };
  }

  return {
    "x-goog-api-key": geminiApiKey
  };
}

async function getServiceAccountAccessToken(credentials) {
  const now = Math.floor(Date.now() / 1000);
  if (serviceAccountToken && serviceAccountToken.expiresAt > now + 60) {
    return serviceAccountToken.accessToken;
  }

  const assertion = createServiceAccountJwt(credentials, now);
  const tokenEndpoint = credentials.token_uri || "https://oauth2.googleapis.com/token";
  const response = await fetch(tokenEndpoint, {
    method: "POST",
    headers: {
      "Content-Type": "application/x-www-form-urlencoded"
    },
    body: new URLSearchParams({
      grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer",
      assertion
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
      body?.error_description ??
      body?.error ??
      bodyText ??
      response.statusText;

    throw new Error(`Google OAuth ${response.status}: ${message}`);
  }

  if (!body?.access_token) {
    throw new Error(`Google OAuth response did not include an access token.\n${bodyText}`);
  }

  const expiresIn = Number(body.expires_in ?? 3600);
  serviceAccountToken = {
    accessToken: body.access_token,
    expiresAt: now + Math.max(60, expiresIn - 60)
  };

  return serviceAccountToken.accessToken;
}

function createServiceAccountJwt(credentials, now) {
  const header = {
    alg: "RS256",
    typ: "JWT"
  };
  const payload = {
    iss: credentials.client_email,
    scope: serviceAccountTokenScope,
    aud: credentials.token_uri || "https://oauth2.googleapis.com/token",
    iat: now,
    exp: now + 3600
  };
  const unsignedToken = `${base64UrlJson(header)}.${base64UrlJson(payload)}`;
  const signature = crypto
    .createSign("RSA-SHA256")
    .update(unsignedToken)
    .sign(credentials.private_key)
    .toString("base64url");

  return `${unsignedToken}.${signature}`;
}

function base64UrlJson(value) {
  return Buffer.from(JSON.stringify(value)).toString("base64url");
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
    situation: cleanString(source.situation, ""),
    scoreGuide: cleanString(source.scoreGuide, "")
  };
}

function readChatHistory(source) {
  if (!Array.isArray(source)) {
    return [];
  }

  return source
    .map((entry) => ({
      role: cleanString(entry?.role, ""),
      text: cleanString(entry?.text, "")
    }))
    .filter((entry) => entry.role && entry.text);
}

function readServiceAccountCredentials(source) {
  if (!source) {
    return {
      credentials: null,
      error: null
    };
  }

  let parsed;
  try {
    parsed = JSON.parse(source);
  } catch {
    return {
      credentials: null,
      error: "GEMINI_SERVICE_ACCOUNT_JSON is set, but it is not valid JSON."
    };
  }

  const credentials = {
    type: cleanString(parsed.type, ""),
    project_id: cleanString(parsed.project_id, ""),
    private_key: cleanString(parsed.private_key, "").replace(/\\n/g, "\n"),
    client_email: cleanString(parsed.client_email, ""),
    token_uri: cleanString(parsed.token_uri, "https://oauth2.googleapis.com/token")
  };

  const missingFields = ["type", "project_id", "private_key", "client_email"]
    .filter((field) => !credentials[field]);

  if (credentials.type !== "service_account") {
    return {
      credentials: null,
      error: "GEMINI_SERVICE_ACCOUNT_JSON must be a Google service_account JSON object."
    };
  }

  if (missingFields.length > 0) {
    return {
      credentials: null,
      error: `GEMINI_SERVICE_ACCOUNT_JSON is missing required field(s): ${missingFields.join(", ")}.`
    };
  }

  return {
    credentials,
    error: null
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

function finiteNumber(value, fallback) {
  const number = Number(value);
  return Number.isFinite(number) ? number : fallback;
}

function readPcm16WavRms(audio) {
  const wav = Buffer.from(audio, "base64");
  if (
    wav.length < 44 ||
    wav.toString("ascii", 0, 4) !== "RIFF" ||
    wav.toString("ascii", 8, 12) !== "WAVE" ||
    wav.readUInt16LE(20) !== 1 ||
    wav.readUInt16LE(34) !== 16
  ) {
    return null;
  }

  let offset = 12;
  while (offset + 8 <= wav.length) {
    const chunkSize = wav.readUInt32LE(offset + 4);
    if (wav.toString("ascii", offset, offset + 4) === "data") {
      const end = Math.min(offset + 8 + chunkSize, wav.length);
      let sum = 0;
      let count = 0;
      for (let sampleOffset = offset + 8; sampleOffset + 1 < end; sampleOffset += 2) {
        const sample = wav.readInt16LE(sampleOffset) / 32768;
        sum += sample * sample;
        count++;
      }

      return count > 0 ? Math.sqrt(sum / count) : 0;
    }

    offset += 8 + chunkSize + (chunkSize % 2);
  }

  return null;
}

function assertGeminiConfigured() {
  if (serviceAccountConfig.error) {
    throw new Error(serviceAccountConfig.error);
  }

  if (!serviceAccountConfig.credentials && !geminiApiKey) {
    throw new Error("GEMINI_API_KEY or GEMINI_SERVICE_ACCOUNT_JSON is not set. Add one to the server environment.");
  }
}

app.listen(port, "0.0.0.0", () => {
  console.log(`Voice score server listening on http://localhost:${port}`);
});
