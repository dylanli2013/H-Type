# H-Type

H-Type is a space-defense minigame for people learning American Sign Language (ASL). Sign the word on an approaching ship, then tap the camera preview to fire. The idea came from Z-Type, a game that made typing practice feel like arcade play.

## Ways to play

| Mode | What you do |
| --- | --- |
| **Arcade** | Clear incoming ships by matching their words. A correct match earns 50 points. A ship crossing the defense line ends the run. Ships get faster as the waves progress. |
| **Vocabulary Practice** | Practice one word at a time without a timer. Tap **Watch sign** for a PopSign demonstration. |
| **Touch Vocabulary** | Practice the same words using on-screen buttons. |
| **Learn** | Browse the vocabulary and replay reference clips. The A–Z list can show fingerspelling videos if you assign clips in Unity. |

## Run the game

1. Install **Unity 6.3 LTS (6000.3.10f1)** through Unity Hub.
2. For a fresh clone, add your personal SLRGTk base beta token to your user-level `.upmconfig.toml` before opening Unity. Keep the token local. [Georgia Tech toolkit setup](https://signdata.cc.gatech.edu/view/toolkit.html)
3. Open the project in Unity Hub. In the Editor, choose **Tools → H-Type → Open Game Scene**.
4. Set the Game view to a portrait layout and press **Play**. In the Windows Editor, allow camera access when prompted to play with signing.

The Android build uses a real ARM64 device running Android 10 or newer. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK through Unity Hub before building. [Android build steps](H-Type.md#build-for-android)

## How recognition works

H-Type uses Georgia Tech’s **SLRGTk 0.2.0** and the **PopSign** gallery. The toolkit returns a word after the player taps the camera preview. H-Type checks that word against the active ships. A match fires the laser, while a recognized word that matches no ship plays a miss sound.

## Find your way around the project

- [Game scene](Assets/H-Type/ASL%20Space%20Defense.unity) opens the main menu and gameplay.
- [Runtime scripts](Assets/H-Type/Runtime) handle the game rules, menus, sign input, visuals, and synthesized audio.
- [Vocabulary](Assets/H-Type/Data/Vocabulary.asset) and [difficulty](Assets/H-Type/Data/Difficulty.asset) are editable in the Unity Inspector.
- [Tests](Assets/H-Type/Tests) cover gameplay rules in Edit Mode and scene behavior in Play Mode. Open **Window → General → Test Runner** to run them.

## Credits

- Sign recognition and reference videos come from [Georgia Tech’s SLRGTk](https://signdata.cc.gatech.edu/view/toolkit.html) and [PopSign](https://www.popsign.org/).
- The typing-game idea was inspired by **Z-Type**.
