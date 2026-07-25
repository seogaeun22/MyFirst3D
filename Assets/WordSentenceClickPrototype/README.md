# Word Sentence Click Prototype

Play the project to open the visual novel title screen. Press `START` first, then choose scene `1` through `7`.

The title screen is a bright romantic visual novel style menu with a large empty artwork area on the left, the title logo on the right, and `START`, `FLOWCHART`, `CONFIG`, and `EXIT` in the lower-right menu area. The prototype scenes are shown only after choosing `START`. It uses the MapleStory typeface from `Assets/WordSentenceClickPrototype/Resources/Fonts`.

Optional title art can be added as a Sprite resource at:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/TitleArtwork.png`

`1` opens the defense-planning sentence mini game. It uses the chapter 1 scene where Hyunbin has to answer Gaeun and Minyong about a defense game idea. The player clicks `적`, `라운드`, and `차별점` in order to complete the colored blanks in a full sentence. The two yellow `라운드` blanks fill together. Wrong clicks immediately reduce the 3 lives shown on screen, and the sentence resolves automatically when all three selection steps are complete.

`2` opens the thought typing mini game. It uses the chapter 5 walk scene where Hyunbin has to sort out what to say to Gaeun. It starts with a warning, then overlapping thought clouds appear inside the game box. Type only the short Gaeun-related sentences in the bottom input display, then press `Enter` to remove that cloud. Other clouds are fakes; typing one reduces HP. HP starts at `3`; when HP reaches `0`, the round fails.

Korean thoughts use a built-in 2-beolsik composer, so Korean words can be typed by their keyboard positions even if Unity does not deliver IME text correctly.

`3` opens the love shout mini game. It uses the Windows default microphone for 3 seconds, records the highest game decibel value, shows a live shout rank, and turns that into an affection gain.

`4` opens the chapter 2 phone scene. The first notification is `현빈씨 지금 뭐해요??`, then script choices appear inside the chat. Choosing a reply adds Hyunbin's scripted answer as the player's bubble, and the final `현빈씨는 좋아하는 게임 있으세요?` prompt lets the player type a free answer for the favorite-game scoring.

`5` opens the chapter 4 phone scene. The phone shows choices for `가은`, `민용`, and sleeping. The sleep route starts Gaeun's late-night LLM chat, runs for 5 scored replies with scenario memory, and ends directly without showing the score as a character message.

`6` opens the chapter 2 favorite-game phone mini game. Gaeun asks `현빈씨는 좋아하는 게임 있으세요?`; the player types an answer, the LLM scores it, and the game shows fixed script reactions. Answers mentioning `더파이널스` pass even if the API is temporarily unavailable.

`7` opens the chapter 6 presentation arrangement mini game. Choose the right card for each of the three slots: `게임 소개`, `핵심 시스템`, and `플레이 영상`.

Edit the word sentence game data here:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/WordSentenceClickConfig.json`

Edit the thought typing game data here:

`Assets/WordSentenceClickPrototype/Resources/ThoughtTypingPrototype/ThoughtTypingConfig.json`

Edit route mini game placement here:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/VisualNovelRouteScenario.json`

Word sentence fields:

- `answerSentences`: accepted sentence answers.
- `wordSlotCount`: how many words the player must pick before resolving.
- `wordFontSize`: moving word size.
- `fakeWords`: extra moving words that should not complete the sentence.
- `wordCounts`: optional count overrides for any word.
- `darknessEnabled`: turns the darkness overlay on or off.
- `darknessAlpha`: darkness strength. `0` is clear, `1` is fully black.
- `spotlightRadius`: bright circle size around the pointer.
- `spotlightSoftness`: soft light falloff around the bright circle.

Thought typing fields:

- `harmfulThoughts`: Gaeun-related sentences to type and remove.
- `protectedThoughts`: fake sentences not to type. If one is typed, HP is reduced.
- `simultaneousThoughtCount`: how many words appear at the same time. The game spawns harmful words at about twice the protected word count.
- `warningText`: start warning text.
- `bubbleText`: text shown at the top of the thought bubble.
- `wordFontSize`: thought word size.
- `maxHealth`: starting HP.
- `fadeInSeconds`: how long the thought takes to appear.
- `fadeOutSeconds`: how long a thought takes to fade away near the end of its lifetime.
- `thoughtLifetimeSeconds`: legacy field. Current clouds stay until typed or the round ends.
- `mistakePenaltySeconds`: time removed after a wrong typed word or protected word.
- `timeLimitSeconds`: time limit. If harmful words remain when it ends, the round fails.

Everything for this prototype is inside `Assets/WordSentenceClickPrototype`.
