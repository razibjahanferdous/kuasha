# Kuasha privacy policy

Kuasha is a Bangla keyboard for Windows. This page says what it does with what you type.

## Typing

Typing works fully offline. Kuasha reads the keys you press so it can turn them into Bangla, and it does this on your computer only. What you type is not sent anywhere, and Kuasha has no servers, no accounts, no analytics and no advertising.

## What is saved on your computer

Kuasha keeps these files, in its own folder (or in `AppData\Local\Kuasha` when it is installed from the Microsoft Store):

- `settings.ini`: your settings
- `user-words.txt`, `user-pairs.txt`: the words you picked from suggestions, so the same word comes first next time
- `apps.ini`: which language you last used in which app
- `stats.ini`: your word count, if you leave the writing count switched on

They never leave your computer. Settings has buttons to forget the learned words and apps, and removing Kuasha can remove all of them.

## Optional smart tools

The smart tools (fix spelling, change tone, reply ideas, dictation) are off until you paste your own Google Gemini API key into Settings. When you use one of them:

- the text you selected is sent to Google's Gemini API, only for that action
- for dictation, the sound from your microphone is sent to Google's Gemini API, only while you hold the dictation key

Google handles that data under its own terms: https://ai.google.dev/gemini-api/terms. Your key is stored encrypted for your Windows account and is sent only to Google.

## Contact

Questions: open an issue at https://github.com/razibjahanferdous/kuasha/issues

Developer: Razib Jahan Ferdous
