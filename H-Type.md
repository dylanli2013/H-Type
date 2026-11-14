# H-Type

Open this project in Unity 6.3 LTS (6000.3.10f1). Choose **Tools → H-Type → Open Game Scene**, then press **Play** in Unity. Use a portrait Game view for the phone layout.

Choose **Play → Arcade** for the timed main mode. Sign a word shown on an approaching ship, then tap or click the camera preview to submit it. A matching sign clears the closest ship showing that word and earns 50 points. The round ends when any ship crosses the defense line. Platforms without camera support for SLRGTk use word buttons.

## Vocabulary Practice

In the Windows Editor or on Android, choose **Play → Vocabulary Practice** and grant camera access. One ship descends and waits until you clear it. Sign the word shown under the ship, then tap or click the camera preview to submit it. Use **Watch sign** to open its PopSign demonstration, then select **Back to practice** to return to the same ship. **Touch Vocabulary** offers the same untimed practice with word buttons.

Fresh clones of a project with SLRGTk enabled need a personal CCG Lab base beta token to restore the packages. Follow the CCG Lab beta guide to add the base registry credential to your user-level `.upmconfig.toml` before starting Unity. Each person needs their own token.

## Learn with reference videos

Learn plays the matching PopSign clip automatically when you open a word. Use **Replay video** to restart it. All 18 starter words have a PopSign clip. To add an A–Z fingerspelling demonstration, assign a Unity Video Clip to the letter's **Reference Video** field in the vocabulary asset.

## Build for Android

1. In Unity Hub, make sure Unity 6000.3.10f1 has **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK**. Unity's Android external tools preferences should point to these modules.
2. Open **File → Build Profiles**, select **Android**, and switch platforms if needed. The build scene list starts with **ASL Space Defense**. The original SampleScene is available in the project.
3. Select **Build** for a local APK, or **Build And Run** with a connected Android phone. SLRGTk requires an ARM64 device running Android 10 (API 29) or later. For a release, configure your own Android package identifier and signing credentials in Player Settings.

## Edit and extend

- **Assets/H-Type/Data/Vocabulary.asset** contains the alphabet and three vocabulary tiers. An assigned **Reference Video** takes precedence over the matching PopSign clip.
- **Assets/H-Type/Data/Difficulty.asset** controls descent speed, spawn pacing and capacity. A Normal run starts at 0.6 units per second across a 12-unit approach, with a four-second spawn interval and three active ships.
- **Assets/H-Type/Prefabs/Enemy Ship.prefab** holds the ship, word label and target brackets.
- **Assets/H-Type/Runtime/ISignInputProvider.cs** is the recognition boundary. **PopSignInputProvider.cs** connects SLRGTk's word recognition event to the existing scoring and targeting. Its supported-word list matches the current PopSign gallery and H-Type word bank.
- **Window → General → Test Runner** runs the Edit Mode logic tests and Play Mode scene tests in **Assets/H-Type/Tests**.

Normal builds use the project's existing URP, uGUI, TextMeshPro, and Input System. Music and effects are synthesized locally. Settings and the shared high score are saved on the device.
