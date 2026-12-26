<p align="center"><img src="logo/kuasha-banner.png" width="620" alt="Kuasha (কুয়াশা)"></p>

# Kuasha (কুয়াশা)

**A Bangla phonetic keyboard for Windows.** Type Bangla the way it sounds, in any app: `ami banglay gan gai` gives আমি বাংলায় গান গাই.

It follows Avro-style key rules, so there is nothing new to learn, and it adds word correction, suggestions that read the word before, themes, and optional AI tools.

![Suggestion bar and language pop-up](docs/ui-bar.png)

## Features

### 1. It understands what you meant

You do not have to spell exactly. Kuasha picks the real word, and keeps the literal spelling as a suggestion.

| You type | You get |
|---|---|
| `amra` | আমরা |
| `kosto` | কষ্ট |
| `dhonnobad` | ধন্যবাদ |
| `ridoyer` | হৃদয়ের |
| `kabbik` | কাব্যিক |
| `board`, `school` | বোর্ড, স্কুল |

### 2. It reads the word before, offline

The same letters give a different word depending on what came before. No internet is used for this.

| Word before | You type | You get |
|---|---|---|
| ফিরে | `ase` | আসে |
| কেমন | `ase` | আছে |
| বই | `pore` | পড়ে |

### 3. Suggestions under the cursor

A small bar follows the cursor with other spellings, word endings (`manushke` gives মানুষকে) and longer words. Move with **Tab** or the **arrow keys**. Kuasha remembers what you pick.

![Suggestions page](docs/ui-settings-2.png)

### 4. A settings window you can read

Every option is a plain switch with an example. Shortcuts are shown as keys, and the Typing page has a box to try things in.

| Typing | Language |
|---|---|
| ![Typing page](docs/ui-settings-1.png) | ![Language page](docs/ui-settings-0.png) |

- **Per-app language:** Kuasha remembers which language you use in each app and switches by itself.
- **Esc** turns a word typed in the wrong language back into English letters.
- **Shift + vowel** types a vowel sign on its own (see [Vowel signs with Shift](#vowel-signs-with-shift)).

### 5. Themes

Six ready-made looks, or pick your own three colours with the colour picker. The suggestion bar, pop-ups, settings window and tray icon all follow.

| Kuasha | Godhuli | Your own colours |
|---|---|---|
| ![Kuasha theme](docs/ui-appearance.png) | ![Godhuli theme](docs/ui-appearance-godhuli.png) | ![Custom theme](docs/ui-appearance-custom.png) |

### 6. Styles, fonts and a bit of fun

Fifteen styles dress the suggestion bar, the pop-ups, the settings window and the tray icon: torn paper, comic book, rickshaw art, nakshi kantha, alpona, chalkboard, neon, pixel and more, or your own picture. **Ctrl+Alt+T** steps to the next style from anywhere.

![Styles](docs/ui-styles.png)

- **Bangla fonts:** ten open-licence font families come with Kuasha, and any `.ttf` you put in the `fonts` folder shows up in the list. The font is for Kuasha's own bar and windows; what you type keeps the font of the app you type in.
- **Day and night styles, festival styles, sounds, typing sparks:** each is a switch you can turn off.
- **Your writing count and badges**, a word of the day, and emoji suggestions.
- Share a style as a `.kuasha` file.

### 7. Everyday Bangla, not only book Bangla

- **Verb forms by rule:** about 19,000 forms such as পোষাবে, মোচড়াবে, হাতড়াবে come out right without being in a word list.
- **Spoken forms:** `jaiboga` → যাইবোগা, `khaisi` → খাইছি, `kormu` → করমু.
- **English inside Bangla:** `example` → এক্সাম্পল, `windowe` → উইন্ডোতে, and the English word itself is offered too.
- Kuasha learns which words you write together and offers them first next time.

### 8. Smart tools (optional)

Select text, press **Ctrl+Alt+Space**, and press a number. You see the result first, then choose to replace or copy.

| Actions menu | Result |
|---|---|
| ![Actions menu](docs/ui-menu.png) | ![Result](docs/ui-menu-result.png) |

- **Fix spelling, make it formal, polite or shorter, write an office letter, suggest replies.**
- **Dictation:** hold **Ctrl** on its own, speak Bangla, let go.
- **Unicode ↔ Bijoy converter**, which needs no key and no internet.

The AI tools use Google Gemini's free tier. **Kuasha ships with no API key.** You paste your own free key into Settings; it is stored encrypted on your computer only and is never part of this repository or the download. Typing itself never uses the internet.

![Smart tools page](docs/ui-settings-3.png)

## Get it

<img src="docs/setup.png" width="420" alt="Kuasha Setup">

- **Download:** take `KuashaSetup.exe` from the [latest release](https://github.com/razibjahanferdous/kuasha/releases/latest) and run it. It installs for your Windows account only, so it asks for no administrator rights, and it puts Kuasha in the Start menu.
- **Update:** run a newer `KuashaSetup.exe`. Your settings and learned words stay.
- **Remove:** Windows Settings → Apps → Kuasha, or `Uninstall.exe` in the install folder. It asks whether to keep your settings.
- **Or build it yourself:** see [Build](#build).

Windows may show a blue "Windows protected your PC" box the first time, because the installer is not signed with a paid certificate. Choose **More info → Run anyway**. It needs only what Windows 10 and 11 already have.

## Use it

1. Open **Kuasha** from the Start menu. A small tile appears in the system tray: **ক** = Bangla, grey **A** = English.
2. Press **F12** (or click the tile) to switch between Bangla and English.
3. Type: `ami banglay gan gai` gives আমি বাংলায় গান গাই.

| Key | What it does |
| --- | --- |
| F12 | Switch Bangla / English (change it in Settings) |
| Tab, arrow keys | Move along the suggestions for the word you are typing. Kuasha remembers your pick. |
| Esc | Turn the word you are typing back into the English letters you pressed |
| Backspace | Removes the last key you pressed, not just the last Bangla letter |
| `.` | Dari (।). Type `..` for a real full stop. |

Right-click the tray tile and choose **Settings** for shortcuts, the starting language, Start with Windows, suggestions, themes and the smart tools. The typing guide with every letter is in the same menu.

## Limits

- It cannot type into programs running as administrator unless Kuasha is also started as administrator.
- In a few apps the suggestion bar cannot find the cursor and shows at the bottom of the window instead.
- Words outside the word lists are typed exactly by the phonetic rules.

## Smart tools

Open **Settings → Smart tools** (or the tray menu) to set these up.

| Tool | How to use it | Needs |
|---|---|---|
| Per-app language | Switch language in an app once with the shortcut. Kuasha switches back to it whenever that app comes to the front. Saved in `apps.ini`. | Nothing |
| Actions menu | Select text, press **Ctrl+Alt+Space**, then press a number. With nothing selected it takes the current line. | Nothing |
| Unicode ↔ Bijoy | Actions menu, item 7. Converts the selection to SutonnyMJ-style text, or back. | Nothing |
| Fix, formal, polite, shorter, office letter | Actions menu, items 1 to 5. You see the result first, then choose Replace or Copy. | Gemini API key (free tier) |
| Reply ideas | Select a message you received, actions menu, item 6. The reply you pick is copied; paste it in the reply box. | Gemini API key (free tier) |
| Dictation | Hold **Ctrl** on its own, speak Bangla, let go. | Gemini API key (free tier) |

Keys are typed into Settings by you, stored encrypted for your Windows account (DPAPI) in `settings.ini`, and never shown again.
One free Gemini key from aistudio.google.com runs all of this. Text is sent to Gemini only when you pick an AI action, and audio only while you hold the dictation key. Typing itself never uses the internet.

The actions menu reads and replaces the selection through the clipboard and puts your clipboard back afterwards.

## Word lists

- `words.txt` is the hand-checked list. Its words always rank first.
- `words-big.txt` adds about 34,000 words in order of how often they are used. It comes from FrequencyWords by Hermit Dave
  (github.com/hermitdave/FrequencyWords, built from OpenSubtitles 2018, content licence CC BY-SA 4.0), cleaned to Bangla words used three or more times.
  Delete the file to go back to the small list.
- `english.txt` maps words typed with their English spelling (`board` → বোর্ড, `school` → স্কুল). Add your own lines as `english bangla`.
- `pairs.txt` records which word usually follows which (about 220,000 pairs counted from the OpenSubtitles 2018 Bangla sentences, opus.nlpl.eu).
  Kuasha uses it offline to choose between sound-alikes from the word before: ফিরে + `ase` → আসে, কেমন + `ase` → আছে, বই + `pore` → পড়ে.
  Delete the file to turn this off.
- `user-words.txt` holds the choices Kuasha learned from you. It stays on your computer.

## Vowel signs with Shift

Shift + a vowel typed on its own gives the sign: `O` → ো, `E` → ে, `A` → া, `I` → ি, `U` → ু, `OI` → ৈ, `OU` → ৌ.
Right after a consonant `I` and `U` still give the long signs (`kI` → কী, `kU` → কূ).
Typed twice on their own they give the long signs: `II` → ী, `UU` → ূ.
A doubled capital gives the full letter: `OO` → ও, `III` → ঈ, `UUU` → ঊ, `OOI` → ঐ, `OOU` → ঔ.
A capital at the start of a longer word is read as a normal letter, so `Ami` is still আমি.

## Build

The C# compiler that ships with Windows is enough. Nothing else to install.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Add `-Test` to also run the engine tests, and `-Setup` to pack `dist\KuashaSetup.exe`, the installer. `-Store` prepares the Microsoft Store package from `store\`.

| Path | What it is |
|---|---|
| `src\Phonetic.cs` | Key rules: Roman letters to Bangla |
| `src\Dict.cs` | Word lists, correction, suggestions, context |
| `src\App.cs`, `src\Theme.cs`, `src\SettingsForm.cs` | Tray app, suggestion bar, themes, settings window |
| `src\Actions.cs`, `src\Ai.cs`, `src\Bijoy.cs` | Actions menu, Gemini calls, dictation, Bijoy converter |
| `src\Fun.cs` | Sounds, typing sparks, writing count, word of the day |
| `src\Setup.cs` | The installer and uninstaller |
| `src\Tests.cs` | Engine tests |

`settings.ini`, `user-words.txt`, `user-pairs.txt`, `stats.ini` and `apps.ini` are created next to the program when it runs. They hold your own settings and learned words and are not part of this repository.

## Credits

Developer: Razib Jahan Ferdous

Word data: `words-big.txt` comes from [FrequencyWords](https://github.com/hermitdave/FrequencyWords) by Hermit Dave (CC BY-SA 4.0), and `pairs.txt` is counted from the [OpenSubtitles 2018](https://opus.nlpl.eu/OpenSubtitles/corpus/version/OpenSubtitles) Bangla sentences in OPUS. Both files carry their source in the first lines.

`english-big.txt` is worked out from the [CMU Pronouncing Dictionary](http://www.speech.cs.cmu.edu/cgi-bin/cmudict) (BSD-style licence).

Fonts in `fonts\`, all under the SIL Open Font Licence, each with its licence file beside it: Noto Sans Bengali, Noto Serif Bengali, Hind Siliguri, Anek Bangla, Tiro Bangla, Baloo Da 2, Galada, Atma, Mina, Alkatra. Many more free Bangla fonts are at lipighor.com and fontbd.com; their licences do not allow passing the files on, so download them there yourself and drop them into the `fonts` folder.

## Licence

The code is under the [MIT licence](LICENSE). What Kuasha does with what you type is in the [privacy policy](PRIVACY.md). The word data in `words-big.txt` and `pairs.txt` keeps the licence of its sources (CC BY-SA 4.0).

## Android

The same typing engine, ported to Java, as an Android keyboard (Android 6.0 and newer). Source is in [`android/`](android).

Download `Kuasha.apk` from the [latest release](https://github.com/razibjahanferdous/kuasha/releases/latest), install it, open the Kuasha app and follow the two steps there.

<img src="docs/android.png" width="300" alt="Kuasha on Android">

- Phonetic Bangla with the same word lists and the same context prediction as the Windows app
- Suggestion strip, next-word suggestions, six themes, Bangla / English switch remembered per app
- No permissions at all, not even internet: nothing you type can leave the phone
- The AI features and voice dictation of the Windows app are not in the Android version

Build it without Gradle or Android Studio projects, only the Android SDK and a JDK:

```
bash android/build.sh
```

The engine is checked against the Windows engine with `android/test/Parity.java`: 45,502 outputs, all identical.
