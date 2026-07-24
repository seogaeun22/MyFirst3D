# Word Sentence Click Prototype

Play the project and press `1` on the start screen.

The mini game shows moving words under full darkness. Move the mouse over the word area, or touch the screen, to reveal a round flashlight spot. Click words to fill the sentence slots. The round resolves automatically when every slot is filled.

If the sentence matches one of the configured answers, the round succeeds. If it is wrong, the round fails immediately. Fake words are mixed into the moving words.

Edit the game data here:

`Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/WordSentenceClickConfig.json`

Fields:

- `answerSentences`: accepted sentence answers. Add or remove lines to change the answer count.
- `wordSlotCount`: how many words the player must pick before resolving.
- `wordFontSize`: moving word size.
- `fakeWords`: extra moving words that should not complete the sentence.
- `wordCounts`: optional count overrides for any word. Answer words keep at least the count needed to make the sentence. Fake-only words can be set to `0` to remove them.
- `darknessEnabled`: turns the darkness overlay on or off.
- `darknessAlpha`: darkness strength. `0` is clear, `1` is fully black.
- `spotlightRadius`: bright circle size around the pointer.
- `spotlightSoftness`: soft light falloff around the bright circle.
- `timeLimitSeconds`: round timer.
- `successResultKey` / `failureResultKey`: result labels shown by the prototype bootstrap.

Everything for this prototype is inside `Assets/WordSentenceClickPrototype`.
