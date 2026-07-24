# Word Sentence Click Prototype

Play the project and press `1`, `2`, or `3` on the start screen.

`1` opens the moving word sentence mini game.

`2` opens the thought typing mini game. It starts with a warning, then many overlapping word clouds appear at the same time. Each word is written inside its own cloud. Type harmful red thoughts in the bottom input display, then press `Enter` to remove that cloud layer. Protected words use a different bright color; typing one reduces HP. Clear the harmful words before the timer ends. HP starts at `3`; when HP reaches `0`, the round fails.

Korean thoughts use a built-in 2-beolsik composer, so Korean words can be typed by their keyboard positions even if Unity does not deliver IME text correctly.

`3` opens the love shout mini game. It uses the Windows default microphone for 3 seconds, records the highest game decibel value, and turns that into an affection gain.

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
- `timeLimitSeconds`: time limit. If harmful words remain when it ends, the round fails.

Everything for this prototype is inside `Assets/WordSentenceClickPrototype`.
