# Word Sentence Click Prototype

Play the project to open the visual novel title screen. Press `START` first, then choose scene `1`, `2`, `3`, or `4`.

The title screen is a bright romantic visual novel style menu with a large empty artwork area on the left, the title logo on the right, and `START`, `FLOWCHART`, `CONFIG`, and `EXIT` in the lower-right menu area. The three prototype scenes are shown only after choosing `START`. It uses the MapleStory typeface from `Assets/WordSentenceClickPrototype/Resources/Fonts`.

Optional title art can be added as a Sprite resource at:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/TitleArtwork.png`

`1` opens the moving word sentence mini game. The timer gauge shrinks as time runs out, words speed up under pressure, and a picked word fails immediately if it cannot lead to any accepted answer.

`2` opens the thought typing mini game. It starts with a warning, then many overlapping word clouds appear at the same time. Each word is written inside its own cloud. Type harmful red thoughts in the bottom input display, then press `Enter` to remove that cloud layer. Protected words use a different bright color; typing one reduces HP. Clear the harmful words before the timer ends. HP starts at `3`; when HP reaches `0`, the round fails.

Korean thoughts use a built-in 2-beolsik composer, so Korean words can be typed by their keyboard positions even if Unity does not deliver IME text correctly.

`3` opens the love shout mini game. It uses the Windows default microphone for 3 seconds, records the highest game decibel value, shows a live shout rank, and turns that into an affection gain.

`4` opens the phone chat check prototype. It starts on a centered vertical phone UI, shows a new message from `가은`, then opens the chat room when the message card is clicked. The profile image is a blank default profile. After the player types and sends any chat message, `가은` replies with `.`. Long messages keep their font size, grow into taller chat bubbles, and the chat history can be scrolled with the mouse wheel or by dragging. The input cursor can be moved by clicking inside the input field or using the arrow keys.

Edit the word sentence game data here:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/WordSentenceClickConfig.json`

Edit the thought typing game data here:

`Assets/WordSentenceClickPrototype/Resources/ThoughtTypingPrototype/ThoughtTypingConfig.json`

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

- `harmfulThoughts`: words to type and remove.
- `protectedThoughts`: words not to type. If one is typed, HP is reduced.
- `simultaneousThoughtCount`: how many words appear at the same time. The game spawns harmful words at about twice the protected word count.
- `warningText`: start warning text.
- `bubbleText`: text shown at the top of the thought bubble.
- `wordFontSize`: thought word size.
- `maxHealth`: starting HP.
- `fadeInSeconds`: how long the thought takes to appear.
- `fadeOutSeconds`: how long a thought takes to fade away near the end of its lifetime.
- `thoughtLifetimeSeconds`: how long each thought stays before it fades out. Harmful thoughts that escape reduce HP.
- `mistakePenaltySeconds`: time removed after a wrong typed word or protected word.
- `timeLimitSeconds`: time limit. If harmful words remain when it ends, the round fails.

Everything for this prototype is inside `Assets/WordSentenceClickPrototype`.
